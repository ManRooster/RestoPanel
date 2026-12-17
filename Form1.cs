using System.Globalization;
using System.Runtime.InteropServices;
using RestoPanel.Core;
using RestoPanel.Enums;
using RestoPanel.Infrastructure;
using RestoPanel.Models;
using RestoPanel.UI;

namespace RestoPanel;

public partial class Form1 : Form
{
    private RestaurantService service = null!;
    private RestaurantState snapshot = new();
    private string databasePath = "";
    private bool demo;
    private int selectedTable = 1;
    private string currentRole = "Garson";
    private string currentPage = "masalar";
    private readonly CultureInfo tr = CultureInfo.GetCultureInfo("tr-TR");
    private Size tableCardSize;
    private Padding tableCardMargin;
    private bool tablesBuilt;
    private readonly System.Windows.Forms.Timer refreshTimer = new() { Interval = 30_000 };
    public bool RequestedLogout { get; private set; }

    public Form1()
    {
        InitializeComponent();
        Icon = BrandAssets.WindowIcon;
        logo.Image = BrandAssets.Emblem;
        DoubleBuffered = true;
        foreach (Label label in Descendants(this).OfType<Label>()) label.UseMnemonic = false;
    }

    public Form1(RestaurantService service, string databasePath, bool demo) : this()
    {
        this.service = service; this.databasePath = databasePath; this.demo = demo;
        ConfigureWorkspace();
        RefreshWorkspace();
        selectedTable = snapshot.Bills.FirstOrDefault(b => !b.IsClosed)?.TableId ?? 1;
        UpdateBill();
        ShowRole(RestaurantService.RoleName(service.CurrentUser!.Role));
        refreshTimer.Tick += (_, _) => Run(RefreshWorkspace, refresh: false);
        refreshTimer.Start();
        FormClosed += (_, _) => refreshTimer.Dispose();
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (System.ComponentModel.LicenseManager.UsageMode == System.ComponentModel.LicenseUsageMode.Designtime) return;
        try { int dark = 1; DwmSetWindowAttribute(Handle, 20, ref dark, sizeof(int)); }
        catch (DllNotFoundException) { }
        catch (EntryPointNotFoundException) { }
    }

    private void ConfigureWorkspace()
    {
        Text = "RestoPanel · Restoran yönetimi" + (demo ? " · DEMO" : "");
        railNoteTitle.Text = "Yerel çalışma alanı";
        railNoteText.Text = "SQLite  /  Otomatik kayıt";
        railNoteState.Text = demo ? "●  Ayrı demo veritabanı" : "●  Çevrimdışı kullanıma hazır";
        workspaceCaption.Text = "OPERASYON MERKEZİ";
        workspaceTitle.Text = "Restoran yönetimi";
        branch.Text = demo ? "DEMO RESTORAN" : "RESTORAN YÖNETİMİ";
        role3.Text = "Sistem";
        user.Text = service.CurrentUser!.FullName;
        avatarText.Text = string.Concat(user.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(s => s[0]));
        AttachContextMenu(profile, ("Şifre değiştir", ChangeOwnPassword), ("Oturumu kapat", () => { RequestedLogout = true; Close(); }));
        foreach (Control child in profile.Controls) child.ContextMenuStrip = profile.ContextMenuStrip;
        user.Click += (_, _) => profile.ContextMenuStrip!.Show(user, new Point(0, user.Height));
        user.Cursor = Cursors.Hand;
        foreach (ModernButton button in new[] { role0, role1, role2, role3 })
            button.Enabled = CanWorkspace(Convert.ToString(button.Tag) ?? "");

        foreach (Label label in new[] { submutfak, subrezervasyon, subtahsilat, subkasa, submenyon, subpersonel, subrapor, subhata, subislem, subtest })
            label.Text = "Veriler yerel veritabanından yüklenir; işlemler otomatik kaydedilir.";
        submutfak.Text = "Siparişe çift tıklayarak hazırlık durumunu ilerlet. Sağ tık menüsünden bekleyen siparişi iptal et.";
        subrezervasyon.Text = "Rezervasyona sağ tıklayarak misafir girişini onayla veya iptal et.";
        substok.Text = "Satılabilir ürün stoğu, girişler ve israf kayıtları. İşlem için ürüne çift tıkla.";
        subpersonel.Text = "Personel hesapları ve roller. Aktiflik veya şifre sıfırlama için sağ tıkla.";
        submenyon.Text = "Ürün ekle, fiyatları düzenle veya satışa kapat. Eski sipariş fiyatları korunur.";
        titlekasa.Text = "Günlük kasa özeti";
        titlehata.Text = "Uyarı kayıtları";
        titletest.Text = "Veri araçları";
        testDescription.Text = "Bakım ve dışa aktarma";
        testNote.Text = "Veritabanı bütünlüğünü denetle, yedek al veya raporu CSV olarak kaydet.";
        test0.Text = "Veritabanını denetle"; test0.Tag = "integrity";
        test1.Text = "Veritabanı yedeği"; test1.Tag = "backup";
        test2.Text = "Raporu dışa aktar"; test2.Tag = "csv";
        test1.Enabled = test2.Enabled = service.CurrentUser.Role == UserRole.Manager;
        gridrezervasyon.Columns[0].HeaderText = "Tarih / saat";
        gridpersonel.Columns[2].HeaderText = "Kullanıcı adı";
        gridstok.Columns[0].HeaderText = "Ürün";
        gridozet.Columns[3].HeaderText = "Seviye";
        gridozet.Columns[0].FillWeight = 18;
        gridozet.Columns[1].FillWeight = 62;
        gridozet.Columns[2].FillWeight = 25;
        gridozet.Columns[3].FillWeight = 16;
        metricozet0title.Text = "GÜNLÜK TAHSİLAT";
        metricstok1title.Text = "BUGÜNKÜ SATIŞ ADEDİ";
        metricstok1note.Text = "Stoktan düşülen ürünler";
        metricstok2title.Text = "BUGÜNKÜ İSRAF ADEDİ";
        metricstok2note.Text = "Kaydedilen israf hareketleri";
        metricsistem0value.Text = $"v{typeof(Form1).Assembly.GetName().Version?.ToString(3)}";
        metricsistem0note.Text = ".NET 10 · Windows Forms";
        metricsistem1value.Text = "SQLite";
        metricsistem1note.Text = "Yerel, kalıcı veri kaydı";
        metricsistem2title.Text = "İŞLEM KAYDI";
        metricsistem2note.Text = "Denetlenebilir hareket geçmişi";

        tableCardSize = tilemasalar1.Size; tableCardMargin = tilemasalar1.Margin;
        billSecondmasalar.Text = "Masayı taşı";
        AttachContextMenu(pagemasalar, ("Yeni masa ekle (Müdür)", () => EditTable(null)));
        reportPeriod.Items.Clear(); reportPeriod.Items.AddRange(["Bugün", "Son 7 gün", "Bu ay"]); reportPeriod.SelectedIndex = 0;
        foreach (DataGridView grid in new[] { billGridmasalar, billGridadisyon, gridmutfak, gridstok, gridpersonel, gridrezervasyon, gridtahsilat, gridkasa })
            grid.CellMouseDown += (_, e) => { if (e.RowIndex >= 0 && e.Button == MouseButtons.Right) { grid.ClearSelection(); grid.Rows[e.RowIndex].Selected = true; grid.CurrentCell = grid.Rows[e.RowIndex].Cells[0]; } };
        gridmutfak.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) Run(() => service.AdvanceOrder((int)gridmutfak.Rows[e.RowIndex].Tag!)); };
        AttachContextMenu(gridmutfak, ("Durumu ilerlet", () => service.AdvanceOrder(SelectedId(gridmutfak))), ("Bekleyen siparişi iptal et", () => CancelSelectedOrder(gridmutfak)));
        foreach (DataGridView grid in new[] { billGridmasalar, billGridadisyon })
            AttachContextMenu(grid, ("Bekleyen ürünü iptal et", () => CancelSelectedOrder(grid)), ("Adisyonu kaydet", SaveReceipt), ("Masayı taşı", TransferSelectedTable),
                ("Boş adisyonu kapat", () => { Bill bill = SelectedBill ?? throw new BusinessException("Açık adisyon yok."); if (Confirm("Boş adisyon kapatılsın mı?")) service.CloseEmptyBill(bill.Id); }
            ));
        AttachContextMenu(gridrezervasyon, ("Misafir geldi", () => service.SetReservationStatus(SelectedId(gridrezervasyon), true)), ("Rezervasyonu iptal et", () => { if (Confirm("Seçili rezervasyon iptal edilsin mi?")) service.SetReservationStatus(SelectedId(gridrezervasyon), false); }));
        gridstok.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) Run(() => EditStock((int)gridstok.Rows[e.RowIndex].Tag!)); };
        AttachContextMenu(gridstok, ("Stok girişi / israf", () => EditStock(SelectedId(gridstok))));
        AttachContextMenu(gridpersonel, ("Aktif / pasif yap", ToggleSelectedUser), ("Geçici şifre belirle", ResetSelectedPassword));
        foreach (DataGridView grid in new[] { gridtahsilat, gridkasa })
            AttachContextMenu(grid, ("Adisyon belgesini kaydet", () => SaveReceipt(SelectedId(grid))), ("Günlük tahsilatı CSV kaydet", () => ExportReport(true)));
        AttachContextMenu(gridrapor, ("Raporu CSV kaydet", () => ExportReport(false)));
        AttachContextMenu(pagemenyon, ("Yeni ürün ekle", () => EditProduct(null)));
        ModernButton addProduct = new() { Text = "+ Yeni ürün", Size = new Size(ScalePixel(160), ScalePixel(38)), Location = new Point(pagemenyon.ClientSize.Width - ScalePixel(192), ScalePixel(112)), Anchor = AnchorStyles.Top | AnchorStyles.Right, BackColor = Theme.Primary, ForeColor = Theme.Text };
        addProduct.Click += (_, _) => Run(() => EditProduct(null));
        pagemenyon.Controls.Add(addProduct); addProduct.BringToFront();
        KeyPreview = true;
        KeyDown += (_, e) => { if (e.KeyCode == Keys.F5) { Run(RefreshWorkspace, false); e.Handled = true; } };
    }

    private void BuildTableCards(FlowLayoutPanel panel)
    {
        foreach (Control control in panel.Controls.Cast<Control>().ToArray()) control.Dispose();
        panel.Controls.Clear();
        foreach (RestaurantTable table in snapshot.Tables.OrderBy(t => t.TableNumber))
        {
            TableCard card = new() { TableNumber = table.TableNumber, Tag = table.Id, Size = tableCardSize, Margin = tableCardMargin, Text = "Masa " + table.TableNumber, BackColor = Theme.Surface, ForeColor = Theme.Text };
            card.Click += Table_Click; panel.Controls.Add(card);
            if (service.CurrentUser!.Role == UserRole.Manager) AttachContextMenu(card, ("Masayı düzenle", () => EditTable(table.Id)), ("Yeni masa ekle", () => EditTable(null)));
        }
    }

    private void RefreshWorkspace()
    {
        snapshot = service.GetSnapshot();
        if (!tablesBuilt || tablesmasalar.Controls.Count != snapshot.Tables.Count || tablesmasalar.Controls.OfType<TableCard>().Any(c => c.TableNumber != snapshot.Tables.Single(t => t.Id == Convert.ToInt32(c.Tag)).TableNumber))
        { BuildTableCards(tablesmasalar); BuildTableCards(tablesadisyon); tablesBuilt = true; }
        UpdateBill(); RenderMenu(productsmenu, false); RenderMenu(productsmenyon, true);
        gridmutfak.Rows.Clear();
        foreach (Bill bill in snapshot.Bills.Where(b => !b.IsClosed))
            foreach (OrderItem item in bill.Items.Where(i => i.Status != OrderStatus.Cancelled))
                AddRow(gridmutfak, item.Id, "#" + item.Id, TableNumber(bill.TableId).ToString("00"), $"{item.Quantity} × {item.ProductName}" + (item.Note.Length > 0 ? " · " + item.Note : ""), Math.Max(0, (int)(DateTime.Now - bill.OpenedAt).TotalMinutes) + " dk", RestaurantService.StatusName(item.Status));
        gridrezervasyon.Rows.Clear();
        foreach (Reservation r in snapshot.Reservations.Where(r => r.EndsAt.Date >= DateTime.Today).OrderBy(r => r.StartsAt))
            AddRow(gridrezervasyon, r.Id, r.StartsAt.ToString("dd.MM HH:mm"), r.GuestName, r.GuestCount, TableNumber(r.TableId).ToString("00"), r.Status == "Confirmed" ? "Onaylandı" : r.Status == "Arrived" ? "Geldi" : "İptal");
        gridstok.Rows.Clear();
        foreach (Product p in snapshot.Products) AddRow(gridstok, p.Id, p.Name, p.StockQuantity + " adet", p.LowStockThreshold + " adet", p.StockQuantity <= p.LowStockThreshold ? "Kritik" : "Yeterli");
        gridpersonel.Rows.Clear();
        foreach (User u in snapshot.Users) AddRow(gridpersonel, u.Id, u.FullName, RestaurantService.RoleName(u.Role), u.Username, u.IsActive ? "Aktif" : "Pasif");
        List<Payment> today = snapshot.Bills.SelectMany(b => b.Payments).Where(p => p.PaidAt.Date == DateTime.Today).OrderByDescending(p => p.PaidAt).ToList();
        foreach (DataGridView grid in new[] { gridtahsilat, gridkasa })
        {
            grid.Rows.Clear();
            foreach (Payment p in today) AddRow(grid, p.BillId, "#" + p.BillId, p.PaidAt.ToString("HH:mm"), p.GetMethodName(), Currency(p.Amount));
        }
        foreach (DataGridView grid in new[] { gridozet, gridhata, gridislem }) grid.Rows.Clear();
        foreach (SystemLog log in snapshot.Logs.OrderByDescending(l => l.Id).Take(200))
        {
            AddRow(gridislem, log.Id, log.CreatedAt.ToString("dd.MM HH:mm:ss"), log.Level, log.Message);
            if (log.Level != "INFO") AddRow(gridhata, log.Id, log.CreatedAt.ToString("dd.MM HH:mm:ss"), log.Level, log.Message);
            if (gridozet.Rows.Count < 20) AddRow(gridozet, log.Id, log.CreatedAt.ToString("HH:mm"), log.Message, snapshot.Users.FirstOrDefault(u => u.Id == log.UserId)?.FullName ?? "Personel", log.Level);
        }
        gridsistem.Rows.Clear();
        AddRow(gridsistem, 0, "Veritabanı", "SQLite · Şema v1", "Bağlı");
        AddRow(gridsistem, 0, "Veri konumu", databasePath, demo ? "Demo" : "Yerel");
        AddRow(gridsistem, 0, "Banka kartı", "Manuel tahsilat kaydı", "POS entegrasyonu yok");
        AddRow(gridsistem, 0, "Adisyon belgesi", "TXT dışa aktarma", "Mali belge değildir");
        int open = snapshot.Bills.Count(b => !b.IsClosed), reserved = snapshot.Tables.Count(t => t.Status == TableStatus.Reserved);
        metricmasalar0value.Text = metricadisyon0value.Text = snapshot.Tables.Count.ToString();
        metricmasalar1value.Text = metricadisyon1value.Text = open.ToString("00");
        metricmasalar2value.Text = metricadisyon2value.Text = reserved.ToString("00");
        metricmasalar2note.Text = metricadisyon2note.Text = "Önümüzdeki iki saat";
        decimal cash = today.Where(p => p.Method == PaymentMethod.Cash).Sum(p => p.Amount), card = today.Where(p => p.Method == PaymentMethod.Card).Sum(p => p.Amount);
        metrictahsilat0value.Text = metrickasa0value.Text = Currency(cash);
        metrictahsilat1value.Text = metrickasa1value.Text = Currency(card);
        metrictahsilat2value.Text = metrickasa2value.Text = metricozet0value.Text = Currency(cash + card);
        metrictahsilat0note.Text = metrickasa0note.Text = today.Count(p => p.Method == PaymentMethod.Cash) + " tahsilat";
        metrictahsilat1note.Text = metrickasa1note.Text = today.Count(p => p.Method == PaymentMethod.Card) + " tahsilat";
        metrictahsilat2note.Text = metrickasa2note.Text = today.Count + " tahsilat";
        metricozet0note.Text = "Bugün kaydedilen tahsilat toplamı";
        metricozet1value.Text = $"{open} / {snapshot.Tables.Count}"; metricozet1note.Text = reserved + " masa rezerve";
        metricstok0value.Text = metricozet2value.Text = snapshot.Products.Count(p => p.StockQuantity <= p.LowStockThreshold).ToString();
        metricstok1value.Text = (-snapshot.StockMovements.Where(m => m.CreatedAt.Date == DateTime.Today && m.Kind == "Sale").Sum(m => m.Quantity)).ToString();
        metricstok2value.Text = (-snapshot.StockMovements.Where(m => m.CreatedAt.Date == DateTime.Today && m.Kind == "Waste").Sum(m => m.Quantity)).ToString();
        metricsistem2value.Text = snapshot.Logs.Count.ToString();
        if (service.CurrentUser!.Role is UserRole.Manager or UserRole.Cashier) RenderReport();
        StyleRows(); ApplyLogFilter(levelhata, gridhata); ApplyLogFilter(levelislem, gridislem);
        footer.Text = $"   RestoPanel / {currentRole} / {PageName(currentPage)}     •     {(demo ? "DEMO · " : "")}Son yenileme {DateTime.Now:HH:mm:ss} · F5 yenile";
    }

    private void UpdateBill()
    {
        RestaurantTable? table = snapshot.Tables.FirstOrDefault(t => t.Id == selectedTable);
        Bill? bill = SelectedBill;
        string status = table?.Status == TableStatus.Occupied ? "DOLU" : table?.Status == TableStatus.Reserved ? "REZERVE" : "BOŞ";
        billTitlemasalar.Text = billTitleadisyon.Text = "Masa " + TableNumber(selectedTable).ToString("00");
        billStatusmasalar.Text = billStatusadisyon.Text = (table?.Area ?? "Salon").ToUpper(tr) + "  •  " + status;
        billTotalmasalar.Text = billTotaladisyon.Text = Currency(bill?.CalculateRemainingAmount() ?? 0m);
        totalCaptionmasalar.Text = totalCaptionadisyon.Text = "KALAN TUTAR";
        foreach (FlowLayoutPanel panel in new[] { tablesmasalar, tablesadisyon })
            foreach (TableCard tile in panel.Controls.OfType<TableCard>())
            {
                int tableId = Convert.ToInt32(tile.Tag);
                RestaurantTable? t = snapshot.Tables.FirstOrDefault(t => t.Id == tableId);
                Bill? tileBill = snapshot.Bills.SingleOrDefault(b => b.TableId == tableId && !b.IsClosed);
                tile.Selected = tableId == selectedTable;
                tile.StatusText = t?.Status == TableStatus.Occupied ? "Dolu" : t?.Status == TableStatus.Reserved ? "Rezerve" : "Boş";
                tile.StatusColor = t?.Status == TableStatus.Occupied ? Theme.Warning : t?.Status == TableStatus.Reserved ? Theme.Violet : Theme.Success;
                tile.MetaText = (t?.Area ?? "Salon") + " · " + (t?.Capacity ?? 4) + " kişi";
                tile.AmountText = tileBill is null ? t?.Status == TableStatus.Reserved ? "Misafir bekleniyor" : "Siparişe hazır" : Currency(tileBill.CalculateRemainingAmount());
            }
        foreach (DataGridView grid in new[] { billGridmasalar, billGridadisyon })
        {
            grid.Rows.Clear();
            if (bill is not null)
                foreach (OrderItem item in bill.Items.Where(i => i.Status != OrderStatus.Cancelled)) AddRow(grid, item.Id, $"{item.Quantity} × {item.ProductName}", Currency(item.CalculateTotal()));
        }
        billPrimaryadisyon.Enabled = bill is not null;
        billSecondmasalar.Enabled = bill is not null;
        billStatusmasalar.ForeColor = billStatusadisyon.ForeColor = table?.Status == TableStatus.Occupied ? Theme.Warning : table?.Status == TableStatus.Reserved ? Theme.Violet : Theme.Success;
        submenu.Text = "Masa " + TableNumber(selectedTable).ToString("00") + " için ürün seçimi · Siparişler ve stoklar otomatik kaydedilir.";
    }

    private void RenderMenu(FlowLayoutPanel panel, bool management)
    {
        foreach (Control c in panel.Controls.Cast<Control>().ToArray()) c.Dispose();
        panel.Controls.Clear();
        string search = management ? searchmenyon.Text : searchmenu.Text;
        foreach (Product p in snapshot.Products.Where(p => management || p.IsAvailable).Where(p => tr.CompareInfo.IndexOf(p.Name + " " + p.Category, search, CompareOptions.IgnoreCase) >= 0))
        {
            SurfacePanel card = new() { Size = new Size(326, 190), Margin = new Padding(0, 0, 16, 16), Padding = new Padding(16), Tag = p.Id };
            Label name = new() { Text = p.Name, UseMnemonic = false, Font = new Font("Segoe UI", 13, FontStyle.Bold), ForeColor = Theme.Text, BackColor = Color.Transparent, Location = new Point(18, 16), Size = new Size(290, 28) };
            Label details = new() { Text = p.Category + " · " + p.StockQuantity + " adet" + (!p.IsAvailable ? " · Satışa kapalı" : ""), ForeColor = Theme.Muted, BackColor = Color.Transparent, Location = new Point(18, 50), Size = new Size(290, 24) };
            Label price = new() { Text = Currency(p.Price), ForeColor = Theme.Cyan, BackColor = Color.Transparent, Font = new Font("Segoe UI", 17, FontStyle.Bold), Location = new Point(18, 82), Size = new Size(290, 34) };
            ModernButton button = new() { Text = management ? "Düzenle" : "+ Siparişe ekle", Tag = p.Id, Size = new Size(290, 40), Location = new Point(18, 132), BackColor = Theme.Primary, ForeColor = Theme.Text, Enabled = management || p.StockQuantity > 0 };
            button.Click += (_, _) => Run(() => { if (management) EditProduct(p.Id); else AddProductOrder(p.Id); });
            card.Controls.AddRange([name, details, price, button]);
            card.Scale(new SizeF(DeviceDpi / 96f, DeviceDpi / 96f));
            panel.Controls.Add(card);
        }
        (management ? menuCountmenyon : menuCountmenu).Text = panel.Controls.Count + " ürün / Tüm kategoriler";
    }

    private bool CanWorkspace(string role) => service.CurrentUser!.Role == UserRole.Manager || RestaurantService.RoleName(service.CurrentUser.Role) == role;
    private void Role_Click(object? sender, EventArgs e) { if (sender is Button b) Run(() => ShowRole(Convert.ToString(b.Tag) ?? "Garson"), false); }
    private void ShowRole(string role)
    {
        if (!CanWorkspace(role)) throw new BusinessException("Bu çalışma alanına erişim yetkiniz yok.");
        currentRole = role;
        navTitle.Text = (role == "Developer" ? "SİSTEM" : role.ToUpper(tr)) + " PANELİ";
        string[] allowed = role switch { "Garson" => ["masalar", "menu", "mutfak", "rezervasyon"], "Kasiyer" => ["adisyon", "tahsilat", "kasa"], "Müdür" => ["ozet", "stok", "menyon", "personel", "rapor"], _ => ["sistem", "hata", "islem", "test"] };
        foreach (ModernButton b in sidebar.Controls.OfType<ModernButton>()) b.Visible = allowed.Contains(Convert.ToString(b.Tag));
        foreach (ModernButton b in new[] { role0, role1, role2, role3 }) b.Selected = Convert.ToString(b.Tag) == role;
        userRole.Text = RestaurantService.RoleName(service.CurrentUser!.Role) + " · Profil menüsü";
        ShowPage(allowed[0]);
    }
    private void Nav_Click(object? sender, EventArgs e) { if (sender is Button b) ShowPage(Convert.ToString(b.Tag) ?? "masalar"); }
    private void ShowPage(string key)
    {
        currentPage = key;
        foreach (Control c in content.Controls) c.Visible = c.Name == "page" + key;
        content.Controls.Find("page" + key, false).FirstOrDefault()?.BringToFront();
        foreach (ModernButton b in sidebar.Controls.OfType<ModernButton>()) b.Selected = Convert.ToString(b.Tag) == key;
        footer.Text = $"   RestoPanel / {currentRole} / {PageName(key)}     •     {(demo ? "DEMO · " : "")}Yerel veritabanına otomatik kayıt · F5 yenile";
    }
    private string PageName(string key) => sidebar.Controls.Find("nav" + key, false).FirstOrDefault()?.Text ?? key;
    private void Table_Click(object? sender, EventArgs e) { if (sender is Button b) { selectedTable = Convert.ToInt32(b.Tag); UpdateBill(); } }
    private void Area_Changed(object? sender, EventArgs e)
    {
        if (sender is not ComboBox box) return;
        FlowLayoutPanel? panel = box.Name == "areamasalar" ? tablesmasalar : tablesadisyon;
        if (panel is null) return;
        foreach (Control tile in panel.Controls) { int id = Convert.ToInt32(tile.Tag); string area = snapshot.Tables.FirstOrDefault(t => t.Id == id)?.Area ?? (id <= 6 ? "Salon" : "Bahçe"); tile.Visible = box.SelectedIndex == 0 || (box.SelectedIndex == 1 ? area == "Salon" : area == "Bahçe"); }
    }
    private void Search_Changed(object? sender, EventArgs e) { if (service is not null) RenderMenu(sender == searchmenu ? productsmenu : productsmenyon, sender != searchmenu); }
    private void LogFilter_Changed(object? sender, EventArgs e) { if (sender is ComboBox box) ApplyLogFilter(box, box == levelhata ? gridhata : gridislem); }
    private static void ApplyLogFilter(ComboBox box, DataGridView grid)
    {
        grid.CurrentCell = null;
        foreach (DataGridViewRow row in grid.Rows) row.Visible = box.SelectedIndex == 0 || Convert.ToString(row.Cells[1].Value) == Convert.ToString(box.SelectedItem);
    }
    private void StyleRows()
    {
        foreach (DataGridView grid in new[] { gridmutfak, gridrezervasyon, gridstok, gridpersonel, gridsistem, gridhata, gridislem })
            foreach (DataGridViewRow row in grid.Rows)
                foreach (DataGridViewCell cell in row.Cells)
                {
                    string value = Convert.ToString(cell.Value) ?? "";
                    cell.Style.ForeColor = value is "Kritik" or "ERROR" or "WARN" or "Hazırlanıyor" ? Theme.Warning : value is "Aktif" or "Hazır" or "Onaylandı" or "Yeterli" or "Bağlı" ? Theme.Success : Theme.Text;
                }
        foreach (DataGridView grid in content.Controls.Cast<Control>().SelectMany(Descendants).OfType<DataGridView>())
        {
            grid.ClearSelection(); grid.CurrentCell = null;
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.Surface;
        }
    }
    private static IEnumerable<Control> Descendants(Control parent)
    {
        foreach (Control child in parent.Controls) { yield return child; foreach (Control nested in Descendants(child)) yield return nested; }
    }
    private int ScalePixel(int value) => (int)Math.Round(value * DeviceDpi / 96f);
    private void Report_Click(object? sender, EventArgs e) => Run(RenderReport, false);
    private void Preview_Click(object? sender, EventArgs e) => Run(() => { if (sender == newReservation) AddReservation(); else if (sender == newStaff) AddStaff(); });
    private void Action_Click(object? sender, EventArgs e) => Run(() =>
    {
        string action = Convert.ToString((sender as Button)?.Tag) ?? "";
        switch (action)
        {
            case "menu": ShowPage("menu"); break;
            case "pay": ShowPaymentDialog(); break;
            case "receipt": SaveReceipt(); break;
            case "integrity": ShowInfo("Veritabanı denetimi", new SqliteRestaurantStore(databasePath).CheckIntegrity() == "ok" ? "Veritabanı bütünlüğü doğrulandı." : "Veritabanı denetimi başarısız. Yedeklerinizi kontrol edin."); break;
            case "backup": BackupDatabase(); break;
            case "csv": ExportReport(true); break;
            default: TransferSelectedTable(); break;
        }
    });

    private Bill? SelectedBill => snapshot.Bills.SingleOrDefault(b => b.TableId == selectedTable && !b.IsClosed);
    private string Currency(decimal value) => value.ToString("C2", tr);
    private int TableNumber(int id) => snapshot.Tables.FirstOrDefault(t => t.Id == id)?.TableNumber ?? id;
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Rectangle area = Screen.FromControl(this).WorkingArea;
        MinimumSize = new Size(Math.Min(MinimumSize.Width, area.Width), Math.Min(MinimumSize.Height, area.Height));
        Size = new Size(Math.Min(Width, area.Width), Math.Min(Height, area.Height));
    }
    private static int SelectedId(DataGridView grid) => grid.SelectedRows.Count == 1 && grid.SelectedRows[0].Tag is int id ? id : throw new BusinessException("Önce listeden bir satır seçin.");
    private static void AddRow(DataGridView grid, int id, params object[] values) => grid.Rows[grid.Rows.Add(values)].Tag = id;
    private bool Confirm(string message) => MessageBox.Show(this, message, "RestoPanel", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
    private void ShowInfo(string title, string message) => MessageBox.Show(this, message, title, MessageBoxButtons.OK, MessageBoxIcon.Information);
    private void Run(Action action, bool refresh = true)
    {
        try { action(); if (refresh) RefreshWorkspace(); }
        catch (BusinessException ex) { MessageBox.Show(this, ex.Message, "İşlem tamamlanamadı", MessageBoxButtons.OK, MessageBoxIcon.Information); }
        catch (ConcurrencyException ex) { MessageBox.Show(this, ex.Message, "Veriler güncellendi", MessageBoxButtons.OK, MessageBoxIcon.Information); RefreshWorkspace(); }
        catch (Exception ex) { AppDiagnostics.Record(ex); MessageBox.Show(this, "İşlem tamamlanamadı. Verileri yenileyip tekrar deneyin. Ayrıntılar yerel hata günlüğüne kaydedildi.", "RestoPanel", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
    private void AttachContextMenu(Control control, params (string Text, Action Action)[] entries)
    {
        ContextMenuStrip menu = new();
        foreach (var entry in entries) menu.Items.Add(entry.Text, null, (_, _) => Run(entry.Action));
        control.ContextMenuStrip = menu;
    }

}
