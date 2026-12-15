using Microsoft.Data.Sqlite;
using RestoPanel.Core;
using RestoPanel.Enums;
using RestoPanel.Infrastructure;
using RestoPanel.Interfaces;
using RestoPanel.Models;
using Xunit;

namespace RestoPanel.Tests;

public sealed class RestaurantTests : IDisposable
{
    private const string Password = "Test-Password-2026";
    private readonly string folder = Path.Combine(Path.GetTempPath(), "RestoPanel-tests-" + Guid.NewGuid().ToString("N"));
    private readonly SqliteRestaurantStore store;
    private readonly RestaurantService service;
    private readonly FixedClock clock = new();

    public RestaurantTests()
    {
        store = new SqliteRestaurantStore(Path.Combine(folder, "test.db"));
        service = new RestaurantService(store, clock);
        service.Setup("Test Manager", "manager", Password);
        service.Login("manager", Password);
    }

    [Fact]
    public void Setup_is_once_and_does_not_seed_production_sales()
    {
        RestaurantState state = store.Load();
        Assert.Equal(12, state.Tables.Count);
        Assert.Empty(state.Bills);
        Assert.Empty(state.Products);
        Assert.Throws<BusinessException>(() => service.Setup("Other", "other", Password));
    }

    [Fact]
    public void Order_survives_restart_and_deducts_stock()
    {
        int product = Product(280m, 10);
        int bill = service.AddOrder(4, product, 2, "Sos ayrı");
        RestaurantState persisted = new SqliteRestaurantStore(store.DatabasePath).Load();
        Assert.Equal(8, persisted.Products.Single().StockQuantity);
        Assert.Equal(560m, persisted.Bills.Single(b => b.Id == bill).CalculateTotal());
        Assert.Equal("Sos ayrı", persisted.Bills.Single().Items.Single().Note);
    }

    [Fact]
    public void Insufficient_stock_does_not_create_bill_or_partial_movement()
    {
        int product = Product(20m, 1);
        int movementCount = store.Load().StockMovements.Count;
        Assert.Throws<BusinessException>(() => service.AddOrder(1, product, 2));
        Assert.Empty(store.Load().Bills);
        Assert.Equal(1, store.Load().Products.Single().StockQuantity);
        Assert.Equal(movementCount, store.Load().StockMovements.Count);
    }

    [Theory]
    [InlineData(0)] [InlineData(-1)] [InlineData(101)]
    public void Order_quantity_is_validated(int quantity)
    {
        int product = Product();
        Assert.Throws<BusinessException>(() => service.AddOrder(1, product, quantity));
    }

    [Fact]
    public void Price_changes_do_not_rewrite_old_order_price()
    {
        int product = Product(80m);
        service.AddOrder(1, product, 2);
        service.SaveProduct(product, "Product", "Food", 100m, 0, 5, true);
        Assert.Equal(160m, store.Load().Bills.Single().CalculateTotal());
    }

    [Fact]
    public void Pending_cancellation_restores_stock_and_releases_empty_table()
    {
        int product = Product(25m, 10);
        service.AddOrder(1, product, 2);
        service.CancelOrder(store.Load().Bills.Single().Items.Single().Id);
        Assert.Equal(10, store.Load().Products.Single().StockQuantity);
        Assert.True(store.Load().Bills.Single().IsClosed);
        Assert.Equal(TableStatus.Available, service.GetSnapshot().Tables.Single(t => t.Id == 1).Status);
    }

    [Fact]
    public void Prepared_order_cannot_be_cancelled_as_unconsumed_stock()
    {
        int product = Product(); service.AddOrder(1, product, 1);
        int item = store.Load().Bills.Single().Items.Single().Id;
        service.AdvanceOrder(item);
        Assert.Throws<BusinessException>(() => service.CancelOrder(item));
    }

    [Fact]
    public void Kitchen_progression_stops_after_served()
    {
        int product = Product(); service.AddOrder(1, product, 1);
        int item = store.Load().Bills.Single().Items.Single().Id;
        service.AdvanceOrder(item); service.AdvanceOrder(item); service.AdvanceOrder(item);
        Assert.Equal(OrderStatus.Served, store.Load().Bills.Single().Items.Single().Status);
        Assert.Throws<BusinessException>(() => service.AdvanceOrder(item));
    }

    [Fact]
    public void Mixed_payment_is_atomic_closes_bill_and_reconstructs_polymorphic_types()
    {
        int bill = service.AddOrder(1, Product(100m), 2);
        service.RegisterPayment(bill, 80m, 120m, 100m, Guid.NewGuid().ToString());
        Bill persisted = new SqliteRestaurantStore(store.DatabasePath).Load().Bills.Single();
        Assert.True(persisted.IsClosed);
        Assert.Equal(0m, persisted.CalculateRemainingAmount());
        CashPayment cash = Assert.IsType<CashPayment>(persisted.Payments.Single(p => p.Method == PaymentMethod.Cash));
        Assert.Equal(20m, cash.CalculateChange());
        Assert.IsType<CardPayment>(persisted.Payments.Single(p => p.Method == PaymentMethod.Card));
        IPayment payment = cash;
        Assert.Contains("Para üstü", payment.GetReceiptSummary());
        Assert.Equal(TableStatus.Available, service.GetSnapshot().Tables.Single(t => t.Id == 1).Status);
    }

    [Fact]
    public void Partial_payment_keeps_bill_open_and_prevents_item_changes()
    {
        int product = Product(100m); int bill = service.AddOrder(1, product, 2);
        service.RegisterPayment(bill, 50m, 0m, 50m, Guid.NewGuid().ToString());
        Assert.False(store.Load().Bills.Single().IsClosed);
        Assert.Equal(150m, store.Load().Bills.Single().CalculateRemainingAmount());
        Assert.Throws<BusinessException>(() => service.AddOrder(1, product, 1));
        Assert.Throws<BusinessException>(() => service.CancelOrder(store.Load().Bills.Single().Items.Single().Id));
    }

    [Fact]
    public void Duplicate_payment_request_is_idempotent_even_after_closure()
    {
        int bill = service.AddOrder(1, Product(100m), 1);
        string request = Guid.NewGuid().ToString();
        service.RegisterPayment(bill, 40m, 60m, 50m, request);
        service.RegisterPayment(bill, 40m, 60m, 50m, request);
        Assert.Equal(2, store.Load().Bills.Single().Payments.Count);
        Assert.Equal(100m, store.Load().Bills.Single().CalculatePaidAmount());
        Assert.Throws<BusinessException>(() => service.RegisterPayment(bill, 50m, 50m, 50m, request));
    }

    [Theory]
    [InlineData(101, 0, 101)] [InlineData(0, 0, 0)] [InlineData(-1, 0, 0)] [InlineData(50, 0, 49)]
    public void Invalid_payments_leave_no_durable_payment(decimal cash, decimal card, decimal received)
    {
        int bill = service.AddOrder(1, Product(100m), 1);
        Assert.Throws<BusinessException>(() => service.RegisterPayment(bill, cash, card, received, Guid.NewGuid().ToString()));
        Assert.Empty(store.Load().Bills.Single().Payments);
        Assert.False(store.Load().Bills.Single().IsClosed);
    }

    [Fact]
    public void Payment_precision_is_not_silently_rounded()
    {
        int bill = service.AddOrder(1, Product(100m), 1);
        Assert.Throws<BusinessException>(() => service.RegisterPayment(bill, 0, 0.001m, 0, Guid.NewGuid().ToString()));
    }

    [Fact]
    public void Waiter_cannot_record_payment_manage_products_or_read_financial_reports()
    {
        int bill = service.AddOrder(1, Product(), 1);
        int user = service.CreateUser("Waiter", "waiter", Password, UserRole.Waiter);
        service.Login("waiter", Password);
        Assert.Throws<BusinessException>(() => service.AddOrder(1, 1, 1)); // forced password change
        service.ChangePassword(Password, Password + "new");
        Assert.Throws<BusinessException>(() => service.RegisterPayment(bill, 1, 0, 1, Guid.NewGuid().ToString()));
        Assert.Throws<BusinessException>(() => service.SaveProduct(null, "Denied", "Food", 10m, 1, 1, true));
        Assert.Throws<BusinessException>(() => service.GetReport(clock.Now.Date, clock.Now.Date.AddDays(1), true));
        Assert.Single(service.GetSnapshot().Users);
        Assert.Equal("[redacted]", service.CurrentUser!.PasswordHash);
    }

    [Fact]
    public void Deactivated_user_cannot_keep_using_existing_session()
    {
        service.CreateUser("Waiter", "waiter", Password, UserRole.Waiter);
        RestaurantService waiter = new(store, clock); waiter.Login("waiter", Password); waiter.ChangePassword(Password, Password + "new");
        service.SetUserActive(store.Load().Users.Single(u => u.Username == "waiter").Id, false);
        Assert.Throws<BusinessException>(() => waiter.GetSnapshot());
    }

    [Fact]
    public void Manager_cannot_disable_own_account()
    {
        Assert.Throws<BusinessException>(() => service.SetUserActive(service.CurrentUser!.Id, false));
    }

    [Fact]
    public void Login_lockout_expires_after_five_minutes()
    {
        for (int i = 0; i < 5; i++) Assert.Throws<BusinessException>(() => service.Login("manager", "wrong"));
        Assert.Throws<BusinessException>(() => service.Login("manager", Password));
        clock.Now = clock.Now.AddMinutes(6);
        Assert.Equal(UserRole.Manager, service.Login("manager", Password).Role);
    }

    [Fact]
    public void Passwords_use_independent_salts_and_constant_length_hashes()
    {
        string first = PasswordHasher.Hash(Password), second = PasswordHasher.Hash(Password);
        Assert.NotEqual(first, second);
        Assert.True(PasswordHasher.Verify(Password, first));
        Assert.False(PasswordHasher.Verify("wrong", first));
        Assert.False(PasswordHasher.Verify(Password, "broken"));
    }

    [Fact]
    public void Reservation_overlap_and_capacity_are_validated()
    {
        DateTime start = clock.Now.AddHours(3);
        service.AddReservation(1, "Guest", "", 2, start);
        Assert.Throws<BusinessException>(() => service.AddReservation(1, "Other", "", 2, start.AddMinutes(30)));
        Assert.Throws<BusinessException>(() => service.AddReservation(2, "Guest", "", 20, start));
        service.AddReservation(1, "Next", "", 2, start.AddHours(2)); // adjacent slots allowed
    }

    [Fact]
    public void Reserved_table_requires_guest_check_in_before_order()
    {
        int p = Product();
        int reservation = service.AddReservation(1, "Guest", "", 2, clock.Now.AddHours(1));
        Assert.Throws<BusinessException>(() => service.AddOrder(1, p, 1));
        service.SetReservationStatus(reservation, true);
        service.AddOrder(1, p, 1);
        Assert.Equal(TableStatus.Occupied, service.GetSnapshot().Tables.Single(t => t.Id == 1).Status);
    }

    [Fact]
    public void Table_transfer_preserves_bill_and_rejects_occupied_target()
    {
        int product = Product(); int bill = service.AddOrder(1, product, 1);
        service.AddOrder(2, product, 1);
        Assert.Throws<BusinessException>(() => service.TransferTable(bill, 2));
        service.TransferTable(bill, 3);
        Assert.Equal(3, store.Load().Bills.Single(b => b.Id == bill).TableId);
    }

    [Fact]
    public void Waste_cannot_make_stock_negative()
    {
        int p = Product(20m, 5);
        Assert.Throws<BusinessException>(() => service.AdjustStock(p, 6, true, "Fire"));
        service.AdjustStock(p, 2, true, "Fire");
        service.AdjustStock(p, 10, false, "Teslimat");
        Assert.Equal(13, store.Load().Products.Single().StockQuantity);
    }

    [Fact]
    public void Reports_are_derived_from_committed_payments_and_closed_sales()
    {
        int bill = service.AddOrder(1, Product(50m), 3);
        service.RegisterPayment(bill, 50, 100, 50, Guid.NewGuid().ToString());
        Assert.Equal(150m, service.GetReport(clock.Now.Date, clock.Now.Date.AddDays(1), true).Sum(r => r.Amount));
        ReportRow product = Assert.Single(service.GetReport(clock.Now.Date, clock.Now.Date.AddDays(1), false));
        Assert.Equal(3, product.Count); Assert.Equal(150m, product.Amount);
        Assert.Empty(service.GetReport(clock.Now.Date.AddDays(-1), clock.Now.Date, false));
    }

    [Fact]
    public void Csv_quotes_special_characters_and_neutralizes_spreadsheet_formulas()
    {
        string csv = RestaurantService.ExportCsv([new ReportRow("=SUM(A1);\"x\"", 1, 2.5m)]);
        Assert.Contains("\"'=SUM(A1);\"\"x\"\"\"", csv);
        Assert.Contains("2,50", csv);
    }

    [Fact]
    public void Stale_revision_is_rejected_without_lost_updates()
    {
        RestaurantState stale = store.Load();
        Product();
        Assert.Throws<ConcurrencyException>(() => store.Save(stale, stale.Version));
        Assert.Single(store.Load().Products);
    }

    [Fact]
    public void Sql_constraint_failure_rolls_back_revision_and_all_changes()
    {
        int p = Product(20m, 10);
        RestaurantState state = store.Load(); int version = state.Version;
        state.Products.Single().StockQuantity = 1;
        state.Products.Add(new Product(99, "Product", "Duplicate", 10m));
        Assert.Throws<SqliteException>(() => store.Save(state, version));
        Assert.Equal(version, store.Load().Version);
        Assert.Equal(10, store.Load().Products.Single().StockQuantity);
    }

    [Fact]
    public void Backup_restores_all_data_and_passes_integrity_check()
    {
        service.AddOrder(1, Product(), 2);
        string backup = Path.Combine(folder, "backup.db");
        service.Backup(backup);
        SqliteRestaurantStore restored = new(backup);
        Assert.Equal("ok", restored.CheckIntegrity());
        Assert.Equal(store.Load().Bills.Single().CalculateTotal(), restored.Load().Bills.Single().CalculateTotal());
        Assert.Throws<BusinessException>(() => service.Backup(store.DatabasePath));
    }

    [Fact]
    public void Sql_like_product_names_are_stored_as_values()
    {
        service.SaveProduct(null, "Soup'); DROP TABLE users;--", "Food", 20m, 5, 1, true);
        Assert.Single(store.Load().Users);
        Assert.Contains("DROP TABLE", store.Load().Products.Single().Name);
    }

    [Fact]
    public void Table_configuration_persists_and_rejects_duplicate_numbers()
    {
        int id = service.SaveTable(null, 50, 8, "Bahçe");
        Assert.Equal(8, store.Load().Tables.Single(t => t.Id == id).Capacity);
        Assert.Throws<BusinessException>(() => service.SaveTable(null, 50, 4, "Salon"));
        service.SaveTable(id, 51, 6, "Salon");
        Assert.Equal(51, store.Load().Tables.Single(t => t.Id == id).TableNumber);
    }

    [Fact]
    public void Occupied_table_and_reserved_capacity_cannot_be_changed_unsafely()
    {
        service.AddOrder(1, Product(), 1);
        Assert.Throws<BusinessException>(() => service.SaveTable(1, 1, 6, "Salon"));
        service.AddReservation(2, "Guest", "", 4, clock.Now.AddHours(3));
        Assert.Throws<BusinessException>(() => service.SaveTable(2, 2, 2, "Salon"));
    }

    [Fact]
    public void Guest_check_in_opens_bill_and_empty_bill_can_be_released()
    {
        int reservation = service.AddReservation(1, "Guest", "", 2, clock.Now.AddHours(1));
        service.SetReservationStatus(reservation, true);
        Assert.Equal(TableStatus.Occupied, service.GetSnapshot().Tables.Single(t => t.Id == 1).Status);
        service.CloseEmptyBill(store.Load().Bills.Single().Id);
        Assert.Equal(TableStatus.Available, service.GetSnapshot().Tables.Single(t => t.Id == 1).Status);
    }

    [Fact]
    public void Very_early_or_expired_reservation_cannot_be_checked_in()
    {
        int early = service.AddReservation(1, "Guest", "", 2, clock.Now.AddDays(5));
        Assert.Throws<BusinessException>(() => service.SetReservationStatus(early, true));
        int expires = service.AddReservation(2, "Other", "", 2, clock.Now.AddHours(1));
        clock.Now = clock.Now.AddHours(4);
        Assert.Throws<BusinessException>(() => service.SetReservationStatus(expires, true));
    }

    [Fact]
    public void Request_guid_formatting_does_not_bypass_duplicate_detection()
    {
        int bill = service.AddOrder(1, Product(100m), 1);
        Guid id = Guid.NewGuid();
        service.RegisterPayment(bill, 20m, 0m, 20m, id.ToString("D"));
        service.RegisterPayment(bill, 20m, 0m, 20m, id.ToString("N").ToUpperInvariant());
        Assert.Single(store.Load().Bills.Single().Payments);
    }

    private int Product(decimal price = 25m, int stock = 20) => service.SaveProduct(null, "Product", "Food", price, stock, 5, true);

    public void Dispose()
    {
        foreach (string file in Directory.GetFiles(folder)) File.Delete(file);
        Directory.Delete(folder);
    }

    private sealed class FixedClock : TimeProvider
    {
        public DateTime Now { get; set; } = new(2026, 12, 15, 12, 0, 0);
        public override DateTimeOffset GetUtcNow() => new(DateTime.SpecifyKind(Now, DateTimeKind.Utc));
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
