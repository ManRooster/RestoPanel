using System.Text;
using RestoPanel.Core;
using RestoPanel.Enums;
using RestoPanel.Models;
using RestoPanel.UI;

namespace RestoPanel;

public partial class Form1
{
    private void EditTable(int? tableId)
    {
        RestaurantTable? table = snapshot.Tables.FirstOrDefault(t => t.Id == tableId);
        using EditorDialog dialog = new(table is null ? "Yeni masa" : "Masa düzenle", "Masa numarası, kapasite ve bölümü düzenle. Dolu masalar değiştirilemez.");
        NumericUpDown number = dialog.NumberField("Masa numarası", table?.TableNumber ?? snapshot.Tables.Max(t => t.TableNumber) + 1, 999);
        NumericUpDown capacity = dialog.NumberField("Kapasite", table?.Capacity ?? 4, 30);
        ComboBox area = dialog.ChoiceField("Bölüm", new[] { new Choice<string>("Salon", "Salon"), new Choice<string>("Bahçe", "Bahçe") }, table?.Area == "Bahçe" ? 1 : 0);
        dialog.SaveRequested = () => service.SaveTable(tableId, (int)number.Value, (int)capacity.Value, EditorDialog.Value<string>(area));
        dialog.ShowDialog(this);
    }

    private void AddProductOrder(int productId)
    {
        Product p = snapshot.Products.Single(p => p.Id == productId);
        using EditorDialog dialog = new("Sipariş ekle", $"Masa {TableNumber(selectedTable):00} · {p.Name} · Birim fiyat {Currency(p.Price)}");
        NumericUpDown quantity = dialog.NumberField("Adet", 1, 100);
        TextBox note = dialog.TextField("Sipariş notu");
        dialog.SaveRequested = () => service.AddOrder(selectedTable, p.Id, (int)quantity.Value, note.Text);
        dialog.ShowDialog(this);
    }

    private void CancelSelectedOrder(DataGridView grid)
    {
        int id = SelectedId(grid);
        if (Confirm("Bekleyen sipariş iptal edilsin mi? Ürünler stoğa geri eklenecek.")) service.CancelOrder(id);
    }

    private void EditProduct(int? productId)
    {
        Product? p = snapshot.Products.FirstOrDefault(p => p.Id == productId);
        using EditorDialog dialog = new(p is null ? "Yeni ürün" : "Ürün düzenle", "Fiyat değişiklikleri eski siparişleri etkilemez. Stok değişiklikleri Stok ekranından yapılır.");
        TextBox name = dialog.TextField("Ürün adı", p?.Name ?? "");
        TextBox category = dialog.TextField("Kategori", p?.Category ?? "Ana yemek");
        NumericUpDown price = dialog.NumberField("Fiyat (TRY)", p?.Price ?? 0m, 1_000_000, 2);
        NumericUpDown stock = dialog.NumberField(p is null ? "Açılış stoğu" : "Mevcut stok", p?.StockQuantity ?? 0);
        stock.Enabled = p is null;
        NumericUpDown threshold = dialog.NumberField("Kritik stok eşiği", p?.LowStockThreshold ?? 5);
        CheckBox available = dialog.CheckField("Satışa açık", p?.IsAvailable ?? true);
        dialog.SaveRequested = () => service.SaveProduct(productId, name.Text, category.Text, price.Value, (int)stock.Value, (int)threshold.Value, available.Checked);
        dialog.ShowDialog(this);
    }

    private void EditStock(int productId)
    {
        Product p = snapshot.Products.Single(p => p.Id == productId);
        using EditorDialog dialog = new("Stok hareketi", p.Name + " · Mevcut stok: " + p.StockQuantity + " adet");
        ComboBox kind = dialog.ChoiceField("İşlem", new[] { new Choice<bool>(false, "Stok girişi"), new Choice<bool>(true, "İsraf / fire") });
        NumericUpDown quantity = dialog.NumberField("Adet", 1);
        TextBox note = dialog.TextField("Açıklama");
        dialog.SaveRequested = () => service.AdjustStock(productId, (int)quantity.Value, EditorDialog.Value<bool>(kind), note.Text);
        dialog.ShowDialog(this);
    }

    private void AddReservation()
    {
        using EditorDialog dialog = new("Rezervasyon oluştur", "Masa kapasitesi ve saat çakışmaları kaydetmeden önce kontrol edilir.");
        ComboBox table = dialog.ChoiceField("Masa", snapshot.Tables.Select(t => new Choice<int>(t.Id, $"Masa {t.TableNumber:00} · {t.Area} · {t.Capacity} kişi")));
        TextBox guest = dialog.TextField("Misafir adı");
        TextBox phone = dialog.TextField("Telefon (isteğe bağlı)");
        NumericUpDown count = dialog.NumberField("Kişi sayısı", 2, 20);
        DateTimePicker time = dialog.DateField("Tarih ve saat", DateTime.Now.AddHours(1));
        NumericUpDown duration = dialog.NumberField("Süre (dakika)", 120, 480);
        dialog.SaveRequested = () => service.AddReservation(EditorDialog.Value<int>(table), guest.Text, phone.Text, (int)count.Value, time.Value, (int)duration.Value);
        dialog.ShowDialog(this);
    }

    private void TransferSelectedTable()
    {
        Bill bill = SelectedBill ?? throw new BusinessException("Taşınacak açık adisyon yok.");
        using EditorDialog dialog = new("Masayı taşı", "Açık adisyon, ürünleriyle birlikte boş bir masaya taşınır.");
        ComboBox table = dialog.ChoiceField("Hedef masa", snapshot.Tables.Where(t => t.Status == TableStatus.Available).Select(t => new Choice<int>(t.Id, $"Masa {t.TableNumber:00} · {t.Area}")));
        dialog.SaveRequested = () => { int target = EditorDialog.Value<int>(table); service.TransferTable(bill.Id, target); selectedTable = target; };
        dialog.ShowDialog(this);
    }

    private void AddStaff()
    {
        using EditorDialog dialog = new("Personel hesabı", "Geçici şifre en az 10 karakter olmalı. Personel ilk girişte şifresini değiştirecek.");
        TextBox name = dialog.TextField("Ad soyad");
        TextBox username = dialog.TextField("Kullanıcı adı");
        TextBox password = dialog.TextField("Geçici şifre", password: true);
        ComboBox role = dialog.ChoiceField("Rol", Enum.GetValues<UserRole>().Select(r => new Choice<UserRole>(r, RestaurantService.RoleName(r))));
        dialog.SaveRequested = () => service.CreateUser(name.Text, username.Text, password.Text, EditorDialog.Value<UserRole>(role));
        dialog.ShowDialog(this);
    }

    private void ToggleSelectedUser()
    {
        User target = snapshot.Users.Single(u => u.Id == SelectedId(gridpersonel));
        if (Confirm(target.FullName + (target.IsActive ? " hesabı devre dışı bırakılsın mı?" : " hesabı aktifleştirilsin mi?"))) service.SetUserActive(target.Id, !target.IsActive);
    }

    private void ResetSelectedPassword()
    {
        int userId = SelectedId(gridpersonel);
        using EditorDialog dialog = new("Şifre sıfırla", "Personel bir sonraki girişte yeni şifre belirlemek zorunda kalacak.");
        TextBox password = dialog.TextField("Geçici şifre", password: true);
        dialog.SaveRequested = () => service.ResetPassword(userId, password.Text);
        dialog.ShowDialog(this);
    }

    private void ChangeOwnPassword() => AccountDialogs.ChangePassword(this, service);

    private void RenderReport()
    {
        (DateTime from, DateTime until) = ReportRange();
        bool byPayment = reportType.SelectedIndex == 1;
        gridrapor.Rows.Clear();
        gridrapor.Columns[0].HeaderText = byPayment ? "Ödeme yöntemi" : "Ürün";
        gridrapor.Columns[1].HeaderText = byPayment ? "İşlem" : "Adet";
        foreach (ReportRow row in service.GetReport(from, until, byPayment)) AddRow(gridrapor, 0, row.Name, row.Count, Currency(row.Amount));
    }

    private (DateTime, DateTime) ReportRange() => (reportPeriod.SelectedIndex switch { 1 => DateTime.Today.AddDays(-6), 2 => new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1), _ => DateTime.Today }, DateTime.Today.AddDays(1));

    private void ExportReport(bool dailyPayments)
    {
        (DateTime from, DateTime until) = dailyPayments ? (DateTime.Today, DateTime.Today.AddDays(1)) : ReportRange();
        var rows = service.GetReport(from, until, dailyPayments || reportType.SelectedIndex == 1);
        using SaveFileDialog dialog = new() { Title = "Raporu dışa aktar", Filter = "CSV dosyası (*.csv)|*.csv", FileName = $"restopanel-rapor-{DateTime.Now:yyyyMMdd-HHmmss}.csv" };
        if (dialog.ShowDialog(this) == DialogResult.OK) { File.WriteAllText(dialog.FileName, RestaurantService.ExportCsv(rows), new UTF8Encoding(true)); ShowInfo("Rapor kaydedildi", "CSV dosyası seçtiğiniz konuma kaydedildi."); }
    }

    private void BackupDatabase()
    {
        using SaveFileDialog dialog = new() { Title = "Veritabanı yedeği", Filter = "SQLite veritabanı (*.db)|*.db", FileName = $"restopanel-yedek-{DateTime.Now:yyyyMMdd-HHmmss}.db" };
        if (dialog.ShowDialog(this) == DialogResult.OK) { service.Backup(dialog.FileName); ShowInfo("Yedek oluşturuldu", "Yedek dosyası oluşturuldu. Geri yükleme adımları kullanım kılavuzundadır."); }
    }

    private void SaveReceipt() => SaveReceipt(SelectedBill?.Id ?? throw new BusinessException("Bu masa için açık adisyon yok."));
    private void SaveReceipt(int billId)
    {
        Bill bill = snapshot.Bills.Single(b => b.Id == billId);
        StringBuilder text = new();
        text.AppendLine("RESTOPANEL — ADİSYON BİLGİ BELGESİ");
        text.AppendLine("Mali belge değildir; e-fatura / ÖKC fişi yerine geçmez.");
        text.AppendLine($"Adisyon #{bill.Id} · Masa {TableNumber(bill.TableId):00} · {bill.OpenedAt:dd.MM.yyyy HH:mm}");
        text.AppendLine(new string('-', 56));
        foreach (OrderItem item in bill.Items.Where(i => i.Status != OrderStatus.Cancelled)) text.AppendLine($"{item.Quantity} × {item.ProductName}  {Currency(item.CalculateTotal())}");
        text.AppendLine(new string('-', 56));
        text.AppendLine("TOPLAM: " + Currency(bill.CalculateTotal()));
        foreach (Payment payment in bill.Payments) text.AppendLine(payment.GetReceiptSummary());
        text.AppendLine("KALAN: " + Currency(bill.CalculateRemainingAmount()));
        using SaveFileDialog dialog = new() { Title = "Adisyon belgesini kaydet", Filter = "Metin belgesi (*.txt)|*.txt", FileName = $"adisyon-{bill.Id}.txt" };
        if (dialog.ShowDialog(this) == DialogResult.OK) File.WriteAllText(dialog.FileName, text.ToString(), new UTF8Encoding(true));
    }
}
