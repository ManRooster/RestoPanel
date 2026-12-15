using System.Globalization;
using Microsoft.Data.Sqlite;
using RestoPanel.Core;
using RestoPanel.Enums;
using RestoPanel.Interfaces;
using RestoPanel.Models;

namespace RestoPanel.Infrastructure;

/// <summary>Normalized local SQLite store. Every write uses a transaction and optimistic revision check.</summary>
public sealed class SqliteRestaurantStore : IRestaurantStore
{
    public string DatabasePath { get; }
    private readonly string connectionString;
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<RestaurantState, Dictionary<string, string>> snapshots = new();

    public SqliteRestaurantStore(string path)
    {
        DatabasePath = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(DatabasePath)!);
        connectionString = new SqliteConnectionStringBuilder { DataSource = DatabasePath, ForeignKeys = true, Pooling = false, DefaultTimeout = 10 }.ToString();
        using SqliteConnection connection = Open();
        using SqliteCommand version = connection.CreateCommand();
        version.CommandText = "PRAGMA user_version;";
        if (Convert.ToInt32(version.ExecuteScalar()) > 1) throw new InvalidOperationException("Veritabanı daha yeni bir RestoPanel sürümüne ait.");
        using SqliteCommand schema = connection.CreateCommand();
        schema.CommandText = Schema;
        schema.ExecuteNonQuery();
    }

    private SqliteConnection Open()
    {
        SqliteConnection connection = new(connectionString);
        connection.Open();
        return connection;
    }

    public RestaurantState Load()
    {
        using SqliteConnection connection = Open();
        using SqliteTransaction transaction = connection.BeginTransaction(deferred: true);
        RestaurantState state = new();
        Read(connection, transaction, "SELECT version FROM app_meta WHERE id=1", r => state.Version = r.GetInt32(0));
        Read(connection, transaction, "SELECT * FROM users ORDER BY id", r => state.Users.Add(new User(I(r, "id"), S(r, "full_name"), S(r, "username"), S(r, "password_hash"), (UserRole)I(r, "role"))
        { IsActive = B(r, "active"), MustChangePassword = B(r, "must_change"), FailedLoginAttempts = I(r, "failed_attempts"), LockedUntil = ND(r, "locked_until") }));
        Read(connection, transaction, "SELECT * FROM products ORDER BY id", r => state.Products.Add(new Product(I(r, "id"), S(r, "name"), S(r, "category"), C(r, "price_cents"))
        { IsAvailable = B(r, "available"), StockQuantity = I(r, "stock"), LowStockThreshold = I(r, "threshold") }));
        Read(connection, transaction, "SELECT * FROM restaurant_tables ORDER BY id", r => state.Tables.Add(new RestaurantTable(I(r, "id"), I(r, "number"), I(r, "capacity"), S(r, "area")) { Status = (TableStatus)I(r, "status") }));
        Read(connection, transaction, "SELECT * FROM bills ORDER BY id", r => state.Bills.Add(new Bill(I(r, "id"), I(r, "table_id"), I(r, "waiter_id"))
        { OpenedAt = D(r, "opened_at"), ClosedAt = ND(r, "closed_at"), IsClosed = B(r, "closed") }));
        Dictionary<int, Bill> bills = state.Bills.ToDictionary(b => b.Id);
        Read(connection, transaction, "SELECT * FROM order_items ORDER BY id", r =>
        {
            Product snapshot = new(I(r, "product_id"), S(r, "product_name"), "Snapshot", C(r, "unit_price_cents"));
            OrderItem item = new(I(r, "id"), I(r, "bill_id"), snapshot, I(r, "quantity"), S(r, "note")) { Status = (OrderStatus)I(r, "status") };
            bills[item.BillId].Items.Add(item);
        });
        Read(connection, transaction, "SELECT * FROM payments ORDER BY id", r =>
        {
            int id = I(r, "id"), billId = I(r, "bill_id"), cashier = I(r, "cashier_id");
            decimal amount = C(r, "amount_cents");
            Payment payment = (PaymentMethod)I(r, "method") == PaymentMethod.Cash
                ? new CashPayment(id, billId, cashier, amount, C(r, "received_cents"))
                : new CardPayment(id, billId, cashier, amount);
            payment.PaidAt = D(r, "paid_at"); payment.Reference = S(r, "reference");
            bills[billId].Payments.Add(payment);
        });
        Read(connection, transaction, "SELECT * FROM reservations ORDER BY id", r => state.Reservations.Add(new Reservation
        { Id = I(r, "id"), TableId = I(r, "table_id"), GuestName = S(r, "guest"), Phone = S(r, "phone"), GuestCount = I(r, "guests"), StartsAt = D(r, "starts_at"), EndsAt = D(r, "ends_at"), Status = S(r, "status") }));
        Read(connection, transaction, "SELECT * FROM stock_movements ORDER BY id", r => state.StockMovements.Add(new StockMovement
        { Id = I(r, "id"), ProductId = I(r, "product_id"), Quantity = I(r, "quantity"), Kind = S(r, "kind"), Note = S(r, "note"), CreatedAt = D(r, "created_at") }));
        Read(connection, transaction, "SELECT * FROM audit_logs ORDER BY id", r => state.Logs.Add(new SystemLog(I(r, "id"), S(r, "level"), S(r, "message"), r.IsDBNull(r.GetOrdinal("user_id")) ? null : I(r, "user_id"), S(r, "details")) { CreatedAt = D(r, "created_at") }));
        transaction.Commit();
        snapshots.Add(state, Fingerprints(state));
        return state;
    }

    public void Save(RestaurantState state, int expectedVersion)
    {
        using SqliteConnection connection = Open();
        using SqliteTransaction transaction = connection.BeginTransaction();
        using SqliteCommand revision = connection.CreateCommand();
        revision.Transaction = transaction;
        revision.CommandText = "UPDATE app_meta SET version=version+1 WHERE id=1 AND version=$expected";
        revision.Parameters.AddWithValue("$expected", expectedVersion);
        if (revision.ExecuteNonQuery() != 1) throw new ConcurrencyException();

        snapshots.TryGetValue(state, out Dictionary<string, string>? baseline);
        foreach (StoreRow row in Rows(state))
        {
            string key = row.Table + ":" + row.Values["id"];
            string fingerprint = System.Text.Json.JsonSerializer.Serialize(row.Values);
            if (baseline is not null && baseline.TryGetValue(key, out string? old) && old == fingerprint) continue;
            Upsert(connection, transaction, row.Table, row.Values);
        }
        transaction.Commit();
        state.Version = expectedVersion + 1;
        snapshots.Remove(state);
        snapshots.Add(state, Fingerprints(state));
    }


    private sealed record StoreRow(string Table, Dictionary<string, object?> Values);
    private static IEnumerable<StoreRow> Rows(RestaurantState state)
    {
        // Table and column identifiers below are fixed application constants; all values are parameters.
        foreach (User u in state.Users) yield return new StoreRow("users", new()
        { ["id"] = u.Id, ["full_name"] = u.FullName, ["username"] = u.Username, ["password_hash"] = u.PasswordHash, ["role"] = (int)u.Role,
            ["active"] = u.IsActive, ["must_change"] = u.MustChangePassword, ["failed_attempts"] = u.FailedLoginAttempts, ["locked_until"] = Date(u.LockedUntil) });
        foreach (Product p in state.Products) yield return new StoreRow("products", new()
        { ["id"] = p.Id, ["name"] = p.Name, ["category"] = p.Category, ["price_cents"] = Cents(p.Price), ["available"] = p.IsAvailable, ["stock"] = p.StockQuantity, ["threshold"] = p.LowStockThreshold });
        foreach (RestaurantTable t in state.Tables) yield return new StoreRow("restaurant_tables", new()
        { ["id"] = t.Id, ["number"] = t.TableNumber, ["capacity"] = t.Capacity, ["area"] = t.Area, ["status"] = (int)t.Status });
        foreach (Bill b in state.Bills) yield return new StoreRow("bills", new()
        { ["id"] = b.Id, ["table_id"] = b.TableId, ["waiter_id"] = b.WaiterId, ["opened_at"] = Date(b.OpenedAt), ["closed_at"] = Date(b.ClosedAt), ["closed"] = b.IsClosed });
        foreach (OrderItem i in state.Bills.SelectMany(b => b.Items)) yield return new StoreRow("order_items", new()
        { ["id"] = i.Id, ["bill_id"] = i.BillId, ["product_id"] = i.ProductId, ["product_name"] = i.ProductName, ["quantity"] = i.Quantity,
            ["unit_price_cents"] = Cents(i.UnitPrice), ["note"] = i.Note, ["status"] = (int)i.Status });
        foreach (Payment p in state.Bills.SelectMany(b => b.Payments)) yield return new StoreRow("payments", new()
        { ["id"] = p.Id, ["bill_id"] = p.BillId, ["cashier_id"] = p.CashierId, ["amount_cents"] = Cents(p.Amount), ["method"] = (int)p.Method,
            ["received_cents"] = Cents(p is CashPayment cash ? cash.ReceivedAmount : 0m), ["paid_at"] = Date(p.PaidAt), ["reference"] = p.Reference });
        foreach (Reservation r in state.Reservations) yield return new StoreRow("reservations", new()
        { ["id"] = r.Id, ["table_id"] = r.TableId, ["guest"] = r.GuestName, ["phone"] = r.Phone, ["guests"] = r.GuestCount,
            ["starts_at"] = Date(r.StartsAt), ["ends_at"] = Date(r.EndsAt), ["status"] = r.Status });
        foreach (StockMovement m in state.StockMovements) yield return new StoreRow("stock_movements", new()
        { ["id"] = m.Id, ["product_id"] = m.ProductId, ["quantity"] = m.Quantity, ["kind"] = m.Kind, ["note"] = m.Note, ["created_at"] = Date(m.CreatedAt) });
        foreach (SystemLog l in state.Logs) yield return new StoreRow("audit_logs", new()
        { ["id"] = l.Id, ["user_id"] = l.UserId, ["level"] = l.Level, ["message"] = l.Message, ["details"] = l.ErrorDetails, ["created_at"] = Date(l.CreatedAt) });
    }
    private static Dictionary<string, string> Fingerprints(RestaurantState state) => Rows(state).ToDictionary(r => r.Table + ":" + r.Values["id"], r => System.Text.Json.JsonSerializer.Serialize(r.Values));

    public void Backup(string destination)
    {
        string fullPath = Path.GetFullPath(destination);
        if (fullPath.Equals(DatabasePath, StringComparison.OrdinalIgnoreCase)) throw new BusinessException("Yedek dosyası mevcut veritabanının üzerine yazılamaz.");
        if (File.Exists(fullPath)) throw new BusinessException("Yedek için yeni bir dosya adı seçin.");
        using SqliteConnection source = Open();
        using SqliteConnection backup = new(new SqliteConnectionStringBuilder { DataSource = fullPath, Pooling = false }.ToString());
        backup.Open();
        source.BackupDatabase(backup);
    }

    public string CheckIntegrity()
    {
        using SqliteConnection connection = Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "PRAGMA quick_check";
        return Convert.ToString(command.ExecuteScalar(), CultureInfo.InvariantCulture) ?? "unknown";
    }

    private static void Read(SqliteConnection c, SqliteTransaction t, string sql, Action<SqliteDataReader> row)
    {
        using SqliteCommand command = c.CreateCommand(); command.Transaction = t; command.CommandText = sql;
        using SqliteDataReader reader = command.ExecuteReader(); while (reader.Read()) row(reader);
    }
    private static void Upsert(SqliteConnection c, SqliteTransaction t, string table, Dictionary<string, object?> values)
    {
        using SqliteCommand command = c.CreateCommand(); command.Transaction = t;
        command.CommandText = $"INSERT INTO {table} ({string.Join(',', values.Keys)}) VALUES ({string.Join(',', values.Keys.Select(k => "$" + k))}) " +
            $"ON CONFLICT(id) DO UPDATE SET {string.Join(',', values.Keys.Where(k => k != "id").Select(k => k + "=excluded." + k))}";
        foreach ((string key, object? value) in values) command.Parameters.AddWithValue("$" + key, value ?? DBNull.Value);
        command.ExecuteNonQuery();
    }
    private static int I(SqliteDataReader r, string name) => r.GetInt32(r.GetOrdinal(name));
    private static string S(SqliteDataReader r, string name) => r.GetString(r.GetOrdinal(name));
    private static bool B(SqliteDataReader r, string name) => I(r, name) != 0;
    private static decimal C(SqliteDataReader r, string name) => r.GetInt64(r.GetOrdinal(name)) / 100m;
    private static DateTime D(SqliteDataReader r, string name) => DateTime.Parse(S(r, name), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
    private static DateTime? ND(SqliteDataReader r, string name) => r.IsDBNull(r.GetOrdinal(name)) ? null : D(r, name);
    private static string? Date(DateTime? value) => value?.ToString("O", CultureInfo.InvariantCulture);
    private static long Cents(decimal value)
    {
        if (value < 0 || decimal.Round(value, 2) != value) throw new BusinessException("Geçersiz parasal hassasiyet.");
        return checked((long)(value * 100m));
    }

    private const string Schema = """
        PRAGMA journal_mode=WAL;
        CREATE TABLE IF NOT EXISTS app_meta(id INTEGER PRIMARY KEY CHECK(id=1), version INTEGER NOT NULL);
        INSERT OR IGNORE INTO app_meta VALUES(1,0);
        CREATE TABLE IF NOT EXISTS users(
          id INTEGER PRIMARY KEY, full_name TEXT NOT NULL, username TEXT NOT NULL COLLATE NOCASE UNIQUE,
          password_hash TEXT NOT NULL, role INTEGER NOT NULL CHECK(role BETWEEN 0 AND 3),
          active INTEGER NOT NULL, must_change INTEGER NOT NULL, failed_attempts INTEGER NOT NULL, locked_until TEXT);
        CREATE TABLE IF NOT EXISTS products(
          id INTEGER PRIMARY KEY, name TEXT NOT NULL COLLATE NOCASE UNIQUE, category TEXT NOT NULL,
          price_cents INTEGER NOT NULL CHECK(price_cents>0), available INTEGER NOT NULL,
          stock INTEGER NOT NULL CHECK(stock>=0), threshold INTEGER NOT NULL CHECK(threshold>=0));
        CREATE TABLE IF NOT EXISTS restaurant_tables(
          id INTEGER PRIMARY KEY, number INTEGER NOT NULL UNIQUE, capacity INTEGER NOT NULL CHECK(capacity>0), area TEXT NOT NULL, status INTEGER NOT NULL);
        CREATE TABLE IF NOT EXISTS bills(
          id INTEGER PRIMARY KEY, table_id INTEGER NOT NULL REFERENCES restaurant_tables(id), waiter_id INTEGER NOT NULL REFERENCES users(id),
          opened_at TEXT NOT NULL, closed_at TEXT, closed INTEGER NOT NULL);
        CREATE UNIQUE INDEX IF NOT EXISTS one_open_bill_per_table ON bills(table_id) WHERE closed=0;
        CREATE TABLE IF NOT EXISTS order_items(
          id INTEGER PRIMARY KEY, bill_id INTEGER NOT NULL REFERENCES bills(id), product_id INTEGER NOT NULL REFERENCES products(id),
          product_name TEXT NOT NULL, quantity INTEGER NOT NULL CHECK(quantity>0), unit_price_cents INTEGER NOT NULL CHECK(unit_price_cents>=0),
          note TEXT NOT NULL, status INTEGER NOT NULL CHECK(status BETWEEN 0 AND 4));
        CREATE TABLE IF NOT EXISTS payments(
          id INTEGER PRIMARY KEY, bill_id INTEGER NOT NULL REFERENCES bills(id), cashier_id INTEGER NOT NULL REFERENCES users(id),
          amount_cents INTEGER NOT NULL CHECK(amount_cents>0), method INTEGER NOT NULL CHECK(method IN (0,1)),
          received_cents INTEGER NOT NULL CHECK(received_cents>=0), paid_at TEXT NOT NULL, reference TEXT NOT NULL UNIQUE);
        CREATE TABLE IF NOT EXISTS reservations(
          id INTEGER PRIMARY KEY, table_id INTEGER NOT NULL REFERENCES restaurant_tables(id), guest TEXT NOT NULL, phone TEXT NOT NULL,
          guests INTEGER NOT NULL CHECK(guests>0), starts_at TEXT NOT NULL, ends_at TEXT NOT NULL,
          status TEXT NOT NULL CHECK(status IN ('Confirmed','Arrived','Cancelled')));
        CREATE TABLE IF NOT EXISTS stock_movements(
          id INTEGER PRIMARY KEY, product_id INTEGER NOT NULL REFERENCES products(id), quantity INTEGER NOT NULL,
          kind TEXT NOT NULL, note TEXT NOT NULL, created_at TEXT NOT NULL);
        CREATE TABLE IF NOT EXISTS audit_logs(
          id INTEGER PRIMARY KEY, user_id INTEGER REFERENCES users(id), level TEXT NOT NULL,
          message TEXT NOT NULL, details TEXT NOT NULL, created_at TEXT NOT NULL);
        CREATE INDEX IF NOT EXISTS payments_paid_at ON payments(paid_at);
        CREATE INDEX IF NOT EXISTS reservations_table_time ON reservations(table_id,starts_at,ends_at);
        PRAGMA user_version=1;
        """;
}
