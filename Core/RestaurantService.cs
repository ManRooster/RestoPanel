using System.Globalization;
using System.Text;
using RestoPanel.Enums;
using RestoPanel.Interfaces;
using RestoPanel.Models;

namespace RestoPanel.Core;

/// <summary>Application use cases. Authorization and business rules run before an atomic store commit.</summary>
public sealed class RestaurantService(IRestaurantStore store, TimeProvider? timeProvider = null)
{
    private readonly TimeProvider clock = timeProvider ?? TimeProvider.System;
    private int? currentUserId;
    private DateTime Now => clock.GetLocalNow().DateTime;
    public bool NeedsSetup => store.Load().Users.Count == 0;
    public User? CurrentUser => currentUserId is int id ? PublicUser(store.Load().Users.SingleOrDefault(u => u.Id == id && u.IsActive)) : null;

    public void Setup(string fullName, string username, string password)
    {
        RestaurantState state = store.Load();
        if (state.Users.Count != 0) throw new BusinessException("İlk kurulum zaten tamamlanmış.");
        state.Users.Add(new User(1, Required(fullName, "Ad soyad"), Username(username), PasswordHasher.Hash(password), UserRole.Manager));
        for (int n = 1; n <= 12; n++) state.Tables.Add(new RestaurantTable(n, n, n % 3 == 0 ? 6 : 4, n <= 6 ? "Salon" : "Bahçe"));
        Log(state, "INFO", "İlk kurulum tamamlandı.", 1);
        store.Save(state, state.Version);
    }

    public User Login(string username, string password)
    {
        currentUserId = null;
        RestaurantState state = store.Load();
        User? user = state.Users.SingleOrDefault(u => u.Username.Equals(username.Trim(), StringComparison.OrdinalIgnoreCase));
        if (user is null || !user.IsActive) throw new BusinessException("Kullanıcı adı veya şifre hatalı.");
        if (user.LockedUntil > Now) throw new BusinessException("Çok fazla başarısız giriş. Beş dakika sonra tekrar deneyin.");
        if (!PasswordHasher.Verify(password, user.PasswordHash))
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= 5) { user.LockedUntil = Now.AddMinutes(5); user.FailedLoginAttempts = 0; }
            Log(state, "WARN", "Başarısız oturum açma.", user.Id);
            store.Save(state, state.Version);
            throw new BusinessException("Kullanıcı adı veya şifre hatalı.");
        }
        user.FailedLoginAttempts = 0;
        user.LockedUntil = null;
        Log(state, "INFO", "Oturum açıldı.", user.Id);
        store.Save(state, state.Version);
        currentUserId = user.Id;
        return PublicUser(user)!;
    }

    public void Logout() => currentUserId = null;

    public RestaurantState GetSnapshot()
    {
        RestaurantState state = store.Load();
        User actor = RequireUser(state);
        RefreshTableStatuses(state);
        if (actor.Role is UserRole.Waiter) state.Bills.RemoveAll(b => b.IsClosed);
        if (actor.Role is UserRole.Developer) { state.Bills.Clear(); state.Reservations.Clear(); }
        if (actor.Role is not UserRole.Manager)
        {
            state.Users.RemoveAll(u => u.Id != actor.Id);
            if (actor.Role is not UserRole.Developer) state.Logs.RemoveAll(l => l.UserId != actor.Id);
        }
        foreach (User user in state.Users) user.PasswordHash = "[redacted]";
        return state;
    }

    public int AddOrder(int tableId, int productId, int quantity, string note = "") => Mutate([UserRole.Waiter, UserRole.Manager], (state, actor) =>
    {
        if (quantity <= 0 || quantity > 100) throw new BusinessException("Adet 1–100 arasında olmalı.");
        RestaurantTable table = Find(state.Tables, tableId, t => t.Id, "Masa");
        Product product = Find(state.Products, productId, p => p.Id, "Ürün");
        if (!product.IsAvailable) throw new BusinessException("Bu ürün satışa kapalı.");
        if (product.StockQuantity < quantity) throw new BusinessException("Yeterli ürün stoğu yok.");
        if (state.Reservations.Any(r => r.TableId == tableId && r.Status == "Confirmed" && r.StartsAt <= Now.AddHours(2) && r.EndsAt > Now))
            throw new BusinessException("Bu masa için yaklaşan rezervasyon var. Önce rezervasyondan misafir girişini onaylayın.");
        Bill? bill = state.Bills.SingleOrDefault(b => b.TableId == table.Id && !b.IsClosed);
        if (bill is null)
        {
            bill = new Bill(Next(state.Bills.Select(b => b.Id)), table.Id, actor.Id) { OpenedAt = Now };
            state.Bills.Add(bill);
        }
        if (bill.Payments.Count > 0) throw new BusinessException("Kısmen ödenmiş adisyona ürün eklenemez.");
        int itemId = Next(state.Bills.SelectMany(b => b.Items).Select(i => i.Id));
        bill.Items.Add(new OrderItem(itemId, bill.Id, product, quantity, Limited(note, 250)));
        product.StockQuantity -= quantity;
        Movement(state, product.Id, -quantity, "Sale", "Adisyon #" + bill.Id);
        table.Status = TableStatus.Occupied;
        Log(state, "INFO", $"Adisyon #{bill.Id}: {quantity} × {product.Name} eklendi.", actor.Id);
        return bill.Id;
    });

    public void AdvanceOrder(int itemId) => Mutate([UserRole.Waiter, UserRole.Manager], (state, actor) =>
    {
        OrderItem item = state.Bills.Where(b => !b.IsClosed).SelectMany(b => b.Items).SingleOrDefault(i => i.Id == itemId)
            ?? throw new BusinessException("Açık sipariş bulunamadı.");
        item.Status = item.Status switch
        {
            OrderStatus.Pending => OrderStatus.Preparing,
            OrderStatus.Preparing => OrderStatus.Ready,
            OrderStatus.Ready => OrderStatus.Served,
            _ => throw new BusinessException("Bu siparişin durumu değiştirilemez.")
        };
        Log(state, "INFO", $"Sipariş #{item.Id}: {StatusName(item.Status)}.", actor.Id);
        return true;
    });

    public void CancelOrder(int itemId) => Mutate([UserRole.Waiter, UserRole.Manager], (state, actor) =>
    {
        Bill bill = state.Bills.SingleOrDefault(b => !b.IsClosed && b.Items.Any(i => i.Id == itemId))
            ?? throw new BusinessException("Açık sipariş bulunamadı.");
        OrderItem item = bill.Items.Single(i => i.Id == itemId);
        if (bill.Payments.Count > 0) throw new BusinessException("Tahsilat yapılmış adisyonda sipariş iptal edilemez.");
        if (item.Status != OrderStatus.Pending) throw new BusinessException("Yalnızca henüz hazırlanmayan sipariş iptal edilebilir.");
        item.Status = OrderStatus.Cancelled;
        Product product = state.Products.Single(p => p.Id == item.ProductId);
        product.StockQuantity += item.Quantity;
        Movement(state, product.Id, item.Quantity, "Return", "İptal edilen sipariş #" + item.Id);
        if (bill.CalculateTotal() == 0) { bill.IsClosed = true; bill.ClosedAt = Now; }
        RefreshTableStatuses(state);
        Log(state, "INFO", $"Sipariş #{itemId} iptal edildi; stok geri alındı.", actor.Id);
        return true;
    });

    public PaymentReceipt RegisterPayment(int billId, decimal cashAmount, decimal cardAmount, decimal receivedCash, string requestId) =>
        Mutate([UserRole.Cashier, UserRole.Manager], (state, actor) =>
        {
            if (!Guid.TryParse(requestId, out Guid parsedRequestId)) throw new BusinessException("Geçersiz işlem kimliği.");
            requestId = parsedRequestId.ToString("N");
            Money(cashAmount); Money(cardAmount); Money(receivedCash);
            Bill bill = Find(state.Bills, billId, b => b.Id, "Adisyon");
            List<Payment> existing = state.Bills.SelectMany(b => b.Payments).Where(p => p.Reference.StartsWith(requestId + ":", StringComparison.Ordinal)).ToList();
            if (existing.Count > 0)
            {
                if (existing.Any(p => p.BillId != billId) || existing.Where(p => p.Method == PaymentMethod.Cash).Sum(p => p.Amount) != cashAmount ||
                    existing.Where(p => p.Method == PaymentMethod.Card).Sum(p => p.Amount) != cardAmount)
                    throw new BusinessException("İşlem kimliği farklı bir ödeme için kullanılmış.");
                return new PaymentReceipt(billId, bill.CalculateRemainingAmount(), existing);
            }
            if (bill.IsClosed) throw new BusinessException("Adisyon zaten kapalı.");
            decimal total = cashAmount + cardAmount;
            if (total <= 0 || total > bill.CalculateRemainingAmount()) throw new BusinessException("Tahsilat sıfırdan büyük ve kalan tutardan küçük veya eşit olmalı.");
            if (receivedCash < cashAmount) throw new BusinessException("Alınan nakit, nakit ödeme tutarını karşılamıyor.");
            List<Payment> payments = [];
            int id = Next(state.Bills.SelectMany(b => b.Payments).Select(p => p.Id));
            if (cashAmount > 0) payments.Add(new CashPayment(id++, billId, actor.Id, cashAmount, receivedCash) { PaidAt = Now, Reference = requestId + ":cash" });
            if (cardAmount > 0) payments.Add(new CardPayment(id, billId, actor.Id, cardAmount) { PaidAt = Now, Reference = requestId + ":card" });
            bill.Payments.AddRange(payments);
            if (bill.CalculateRemainingAmount() == 0) { bill.IsClosed = true; bill.ClosedAt = Now; }
            RefreshTableStatuses(state);
            Log(state, "INFO", $"Adisyon #{billId}: {total.ToString("F2", CultureInfo.InvariantCulture)} TRY tahsilat kaydedildi.", actor.Id);
            return new PaymentReceipt(billId, bill.CalculateRemainingAmount(), payments);
        });

    public void TransferTable(int billId, int targetId) => Mutate([UserRole.Waiter, UserRole.Manager], (state, actor) =>
    {
        RefreshTableStatuses(state);
        Bill bill = Find(state.Bills, billId, b => b.Id, "Adisyon");
        RestaurantTable target = Find(state.Tables, targetId, t => t.Id, "Masa");
        if (bill.IsClosed || bill.Payments.Count != 0) throw new BusinessException("Yalnızca tahsilatsız açık adisyon taşınabilir.");
        if (target.Status != TableStatus.Available) throw new BusinessException("Hedef masa boş olmalı.");
        bill.TableId = target.Id;
        RefreshTableStatuses(state);
        Log(state, "INFO", $"Adisyon #{billId}, masa {target.TableNumber} üzerine taşındı.", actor.Id);
        return true;
    });

    public int SaveTable(int? id, int number, int capacity, string area) => Mutate([UserRole.Manager], (state, actor) =>
    {
        if (number is < 1 or > 999 || capacity is < 1 or > 30 || area is not ("Salon" or "Bahçe")) throw new BusinessException("Masa numarası 1–999, kapasite 1–30 arasında ve bölüm Salon veya Bahçe olmalı.");
        if (state.Tables.Any(t => t.Id != id && t.TableNumber == number)) throw new BusinessException("Bu masa numarası zaten kullanılıyor.");
        RestaurantTable table;
        if (id is int tableId)
        {
            table = Find(state.Tables, tableId, t => t.Id, "Masa");
            if (state.Bills.Any(b => !b.IsClosed && b.TableId == tableId)) throw new BusinessException("Dolu masa düzenlenemez.");
            if (state.Reservations.Any(r => r.TableId == tableId && r.Status == "Confirmed" && r.EndsAt > Now && r.GuestCount > capacity)) throw new BusinessException("Kapasite, mevcut rezervasyonlardaki kişi sayısından az olamaz.");
        }
        else { table = new RestaurantTable(Next(state.Tables.Select(t => t.Id)), number, capacity, area); state.Tables.Add(table); }
        table.TableNumber = number; table.Capacity = capacity; table.Area = area;
        Log(state, "INFO", $"Masa {number}: {capacity} kişi, {area} olarak kaydedildi.", actor.Id);
        return table.Id;
    });

    public void CloseEmptyBill(int billId) => Mutate([UserRole.Waiter, UserRole.Manager], (state, actor) =>
    {
        Bill bill = Find(state.Bills, billId, b => b.Id, "Adisyon");
        if (bill.IsClosed || bill.CalculateTotal() != 0 || bill.Payments.Count != 0) throw new BusinessException("Yalnızca boş ve tahsilatsız adisyon kapatılabilir.");
        bill.IsClosed = true; bill.ClosedAt = Now;
        RefreshTableStatuses(state);
        Log(state, "INFO", $"Boş adisyon #{billId} kapatıldı.", actor.Id);
        return true;
    });

    public int SaveProduct(int? id, string name, string category, decimal price, int initialStock, int threshold, bool available) =>
        Mutate([UserRole.Manager], (state, actor) =>
        {
            Money(price);
            if (price <= 0 || price > 1_000_000 || initialStock < 0 || threshold < 0) throw new BusinessException("Fiyat pozitif, stok değerleri sıfır veya pozitif olmalı.");
            name = Required(name, "Ürün adı"); category = Required(category, "Kategori");
            if (state.Products.Any(p => p.Id != id && p.Name.Equals(name, StringComparison.OrdinalIgnoreCase))) throw new BusinessException("Bu ürün adı zaten kullanılıyor.");
            Product product;
            if (id is int productId) product = Find(state.Products, productId, p => p.Id, "Ürün");
            else
            {
                product = new Product(Next(state.Products.Select(p => p.Id)), name, category, price) { StockQuantity = initialStock };
                state.Products.Add(product);
                if (initialStock > 0) Movement(state, product.Id, initialStock, "Opening", "Açılış stoğu");
            }
            product.Name = name; product.Category = category; product.Price = price;
            product.LowStockThreshold = threshold; product.IsAvailable = available;
            Log(state, "INFO", $"Ürün kaydedildi: {name}.", actor.Id);
            return product.Id;
        });

    public void AdjustStock(int productId, int quantity, bool waste, string note) => Mutate([UserRole.Manager], (state, actor) =>
    {
        if (quantity <= 0 || quantity > 100_000) throw new BusinessException("Stok adedi 1–100.000 arasında olmalı.");
        Product product = Find(state.Products, productId, p => p.Id, "Ürün");
        if (waste && quantity > product.StockQuantity) throw new BusinessException("İsraf miktarı mevcut stoğu aşamaz.");
        note = Required(note, "İşlem açıklaması");
        int delta = waste ? -quantity : quantity;
        product.StockQuantity = checked(product.StockQuantity + delta);
        Movement(state, productId, delta, waste ? "Waste" : "Restock", note);
        Log(state, "INFO", $"Stok: {product.Name}, {delta:+0;-0} adet. {note}", actor.Id);
        return true;
    });

    public int AddReservation(int tableId, string guest, string phone, int count, DateTime start, int minutes = 120) => Mutate([UserRole.Waiter, UserRole.Manager], (state, actor) =>
    {
        RestaurantTable table = Find(state.Tables, tableId, t => t.Id, "Masa");
        if (count < 1 || count > table.Capacity) throw new BusinessException("Kişi sayısı masa kapasitesini aşamaz.");
        if (start < Now || start > Now.AddYears(1) || minutes is < 30 or > 480) throw new BusinessException("Geçerli bir gelecek tarih ve 30–480 dakika süre seçin.");
        DateTime end = start.AddMinutes(minutes);
        if (state.Reservations.Any(r => r.TableId == tableId && r.Status == "Confirmed" && start < r.EndsAt && end > r.StartsAt))
            throw new BusinessException("Bu masa için aynı saatlerde başka rezervasyon var.");
        if (start < Now.AddHours(2) && state.Bills.Any(b => b.TableId == tableId && !b.IsClosed)) throw new BusinessException("Yaklaşan rezervasyon için boş bir masa seçin.");
        Reservation reservation = new() { Id = Next(state.Reservations.Select(r => r.Id)), TableId = tableId, GuestName = Required(guest, "Misafir adı"),
            Phone = Limited(phone, 30), GuestCount = count, StartsAt = start, EndsAt = end };
        state.Reservations.Add(reservation);
        RefreshTableStatuses(state);
        Log(state, "INFO", $"Rezervasyon #{reservation.Id}, masa {table.TableNumber} için oluşturuldu.", actor.Id);
        return reservation.Id;
    });

    public void SetReservationStatus(int id, bool arrived) => Mutate([UserRole.Waiter, UserRole.Manager], (state, actor) =>
    {
        Reservation reservation = Find(state.Reservations, id, r => r.Id, "Rezervasyon");
        if (reservation.Status != "Confirmed") throw new BusinessException("Bu rezervasyon zaten sonuçlandırılmış.");
        if (arrived && state.Bills.Any(b => b.TableId == reservation.TableId && !b.IsClosed)) throw new BusinessException("Masa halen dolu.");
        if (arrived && (reservation.StartsAt > Now.AddHours(2) || reservation.EndsAt <= Now)) throw new BusinessException("Misafir girişi rezervasyon başlangıcından iki saat önce ve bitişinden önce yapılabilir.");
        reservation.Status = arrived ? "Arrived" : "Cancelled";
        if (arrived) state.Bills.Add(new Bill(Next(state.Bills.Select(b => b.Id)), reservation.TableId, actor.Id) { OpenedAt = Now });
        RefreshTableStatuses(state);
        Log(state, "INFO", $"Rezervasyon #{id}: {(arrived ? "misafir geldi" : "iptal")}.", actor.Id);
        return true;
    });

    public int CreateUser(string fullName, string username, string password, UserRole role) => Mutate([UserRole.Manager], (state, actor) =>
    {
        username = Username(username);
        if (!Enum.IsDefined(role)) throw new BusinessException("Geçersiz rol.");
        if (state.Users.Any(u => u.Username.Equals(username, StringComparison.OrdinalIgnoreCase))) throw new BusinessException("Bu kullanıcı adı zaten var.");
        User user = new(Next(state.Users.Select(u => u.Id)), Required(fullName, "Ad soyad"), username, PasswordHasher.Hash(password), role) { MustChangePassword = true };
        state.Users.Add(user);
        Log(state, "INFO", $"Personel oluşturuldu: {username} ({RoleName(role)}).", actor.Id);
        return user.Id;
    });

    public void SetUserActive(int userId, bool active) => Mutate([UserRole.Manager], (state, actor) =>
    {
        User target = Find(state.Users, userId, u => u.Id, "Personel");
        if (!active && target.Id == actor.Id) throw new BusinessException("Kendi hesabınızı devre dışı bırakamazsınız.");
        if (!active && target.Role == UserRole.Manager && state.Users.Count(u => u.IsActive && u.Role == UserRole.Manager) <= 1)
            throw new BusinessException("En az bir aktif müdür kalmalı.");
        target.IsActive = active;
        Log(state, "INFO", $"Personel {target.Username}: {(active ? "aktif" : "pasif")}.", actor.Id);
        return true;
    });

    public void ResetPassword(int userId, string temporaryPassword) => Mutate([UserRole.Manager], (state, actor) =>
    {
        User target = Find(state.Users, userId, u => u.Id, "Personel");
        if (target.Id == actor.Id) throw new BusinessException("Kendi şifrenizi profil menüsünden değiştirin.");
        target.PasswordHash = PasswordHasher.Hash(temporaryPassword); target.MustChangePassword = true;
        target.FailedLoginAttempts = 0; target.LockedUntil = null;
        Log(state, "INFO", $"Personel şifresi sıfırlandı: {target.Username}.", actor.Id);
        return true;
    });

    public void ChangePassword(string oldPassword, string newPassword)
    {
        RestaurantState state = store.Load();
        User actor = RequireUser(state, allowPasswordChange: true);
        if (!PasswordHasher.Verify(oldPassword, actor.PasswordHash)) throw new BusinessException("Mevcut şifre hatalı.");
        if (oldPassword == newPassword) throw new BusinessException("Yeni şifre mevcut şifreden farklı olmalı.");
        actor.PasswordHash = PasswordHasher.Hash(newPassword); actor.MustChangePassword = false;
        Log(state, "INFO", "Şifre değiştirildi.", actor.Id);
        store.Save(state, state.Version);
    }

    public IReadOnlyList<ReportRow> GetReport(DateTime from, DateTime until, bool byPayment)
    {
        RestaurantState state = store.Load();
        RequireUser(state, UserRole.Manager, UserRole.Cashier);
        if (until <= from) throw new BusinessException("Rapor tarih aralığı geçersiz.");
        if (byPayment)
            return state.Bills.SelectMany(b => b.Payments).Where(p => p.PaidAt >= from && p.PaidAt < until)
                .GroupBy(p => p.GetMethodName()).Select(g => new ReportRow(g.Key, g.Count(), g.Sum(p => p.Amount))).OrderByDescending(r => r.Amount).ToList();
        return state.Bills.Where(b => b.IsClosed && b.ClosedAt >= from && b.ClosedAt < until)
            .SelectMany(b => b.Items).Where(i => i.Status != OrderStatus.Cancelled)
            .GroupBy(i => i.ProductName).Select(g => new ReportRow(g.Key, g.Sum(i => i.Quantity), g.Sum(i => i.CalculateTotal())))
            .OrderByDescending(r => r.Amount).ToList();
    }

    public void Backup(string destination)
    {
        RestaurantState state = store.Load(); RequireUser(state, UserRole.Manager);
        store.Backup(destination);
    }

    public static string ExportCsv(IEnumerable<ReportRow> rows)
    {
        static string Cell(string value)
        {
            if (value.Length > 0 && "=+-@\t\r".Contains(value[0])) value = "'" + value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
        StringBuilder result = new("Kalem;Adet;Tutar (TRY)\r\n");
        foreach (ReportRow row in rows) result.AppendLine($"{Cell(row.Name)};{row.Count};{row.Amount.ToString("F2", CultureInfo.GetCultureInfo("tr-TR"))}");
        return result.ToString();
    }

    public static string RoleName(UserRole role) => role switch { UserRole.Waiter => "Garson", UserRole.Cashier => "Kasiyer", UserRole.Manager => "Müdür", _ => "Developer" };
    public static string StatusName(OrderStatus status) => status switch { OrderStatus.Pending => "Bekliyor", OrderStatus.Preparing => "Hazırlanıyor", OrderStatus.Ready => "Hazır", OrderStatus.Served => "Servis edildi", _ => "İptal" };

    private T Mutate<T>(UserRole[] roles, Func<RestaurantState, User, T> action)
    {
        RestaurantState state = store.Load();
        User actor = RequireUser(state, roles);
        T result = action(state, actor);
        store.Save(state, state.Version);
        return result;
    }

    private User RequireUser(RestaurantState state, params UserRole[] roles) => RequireUser(state, false, roles);
    private User RequireUser(RestaurantState state, bool allowPasswordChange, params UserRole[] roles)
    {
        User actor = state.Users.SingleOrDefault(u => u.Id == currentUserId && u.IsActive) ?? throw new BusinessException("Oturumunuz sona erdi. Yeniden giriş yapın.");
        if (!allowPasswordChange && actor.MustChangePassword) throw new BusinessException("Devam etmeden önce geçici şifrenizi değiştirin.");
        if (roles.Length > 0 && !roles.Contains(actor.Role)) throw new BusinessException("Bu işlem için yetkiniz yok.");
        return actor;
    }

    private void RefreshTableStatuses(RestaurantState state)
    {
        foreach (RestaurantTable table in state.Tables)
            table.Status = state.Bills.Any(b => !b.IsClosed && b.TableId == table.Id) ? TableStatus.Occupied :
                state.Reservations.Any(r => r.TableId == table.Id && r.Status == "Confirmed" && r.StartsAt <= Now.AddHours(2) && r.EndsAt > Now)
                ? TableStatus.Reserved : TableStatus.Available;
    }

    private void Log(RestaurantState state, string level, string message, int userId) =>
        state.Logs.Add(new SystemLog(Next(state.Logs.Select(l => l.Id)), level, message, userId) { CreatedAt = Now });
    private void Movement(RestaurantState state, int productId, int quantity, string kind, string note) =>
        state.StockMovements.Add(new StockMovement { Id = Next(state.StockMovements.Select(m => m.Id)), ProductId = productId, Quantity = quantity, Kind = kind, Note = note, CreatedAt = Now });
    private static int Next(IEnumerable<int> ids) => ids.DefaultIfEmpty(0).Max() + 1;
    private static T Find<T>(IEnumerable<T> values, int id, Func<T, int> key, string name) where T : class => values.SingleOrDefault(v => key(v) == id) ?? throw new BusinessException(name + " bulunamadı.");
    private static string Required(string value, string name) => string.IsNullOrWhiteSpace(value) ? throw new BusinessException(name + " boş olamaz.") : Limited(value.Trim(), 100);
    private static string Limited(string value, int max) => value.Length > max ? throw new BusinessException($"Metin en fazla {max} karakter olabilir.") : value.Trim();
    private static string Username(string value)
    {
        string result = Required(value, "Kullanıcı adı").ToLowerInvariant();
        if (result.Length < 3 || result.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not '_' and not '.')) throw new BusinessException("Kullanıcı adı en az 3 karakter; harf, rakam, alt çizgi veya nokta içermeli.");
        return result;
    }
    private static void Money(decimal value)
    {
        if (value < 0 || value > 100_000_000 || decimal.Round(value, 2) != value) throw new BusinessException("Tutar negatif olamaz ve en fazla iki ondalık basamak içerebilir.");
    }
    private static User? PublicUser(User? user) => user is null ? null : new User(user.Id, user.FullName, user.Username, "[redacted]", user.Role) { IsActive = user.IsActive, MustChangePassword = user.MustChangePassword };
}
