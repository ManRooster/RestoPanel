using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace RestoPanel
{
    public partial class Form1 : Form
    {
        private string currentRole = "Garson";
        private int selectedTable = 4;
        private readonly CultureInfo tr = CultureInfo.GetCultureInfo("tr-TR");
        public Form1()
        {
            InitializeComponent();
            DoubleBuffered = true;
            LoadSampleData();
            ShowRole("Garson");
        }
        private void LoadSampleData()
        {
            gridmutfak.Rows.Add(new object[] { "#1044", "04", "2 Izgara tavuk, 1 Makarna", "12 dk", "Hazırlanıyor" });
            gridmutfak.Rows.Add(new object[] { "#1046", "06", "2 Mercimek çorbası", "4 dk", "Hazır" });
            gridmutfak.Rows.Add(new object[] { "#1048", "08", "3 Köri soslu tavuk", "8 dk", "Hazırlanıyor" });
            gridmutfak.Rows.Add(new object[] { "#1042", "02", "2 Mantarlı makarna", "18 dk", "Servis edildi" });
            gridrezervasyon.Rows.Add(new object[] { "19:30", "Ayşe K.", "4", "03", "Onaylandı" });
            gridrezervasyon.Rows.Add(new object[] { "20:00", "Mehmet T.", "2", "09", "Onaylandı" });
            gridtahsilat.Rows.Add(new object[] { "#1043", "16:05", "Banka kartı", "₺780" });
            gridtahsilat.Rows.Add(new object[] { "#1041", "15:41", "Nakit", "₺620" });
            gridtahsilat.Rows.Add(new object[] { "#1040", "15:28", "Banka kartı", "₺1.140" });
            gridkasa.Rows.Add(new object[] { "#1043", "16:05", "Banka kartı", "₺780" });
            gridkasa.Rows.Add(new object[] { "#1041", "15:41", "Nakit", "₺620" });
            gridkasa.Rows.Add(new object[] { "#1040", "15:28", "Banka kartı", "₺1.140" });
            gridozet.Rows.Add(new object[] { "16:05", "Masa 03 · Kart ödemesi", "Elif Yılmaz", "₺780" });
            gridozet.Rows.Add(new object[] { "15:52", "Masa 08 · Sipariş açıldı", "Furkan Erdoğmuş", "₺875" });
            gridozet.Rows.Add(new object[] { "15:30", "Stok girişi", "Ahmet Demir", "₺1.250" });
            gridstok.Rows.Add(new object[] { "Tavuk göğsü", "2,4 kg", "5 kg", "Kritik" });
            gridstok.Rows.Add(new object[] { "Krema", "3 kutu", "6 kutu", "Kritik" });
            gridstok.Rows.Add(new object[] { "Limon", "1,2 kg", "2 kg", "Kritik" });
            gridstok.Rows.Add(new object[] { "Makarna", "12 kg", "4 kg", "Yeterli" });
            gridpersonel.Rows.Add(new object[] { "Furkan Erdoğmuş", "Garson", "12:00 – 20:00", "Aktif" });
            gridpersonel.Rows.Add(new object[] { "Elif Yılmaz", "Kasiyer", "12:00 – 20:00", "Aktif" });
            gridpersonel.Rows.Add(new object[] { "Ahmet Demir", "Müdür", "09:00 – 18:00", "Aktif" });
            gridrapor.Rows.Add(new object[] { "Izgara tavuk", "18", "₺5.040" });
            gridrapor.Rows.Add(new object[] { "Mantarlı makarna", "15", "₺3.600" });
            gridrapor.Rows.Add(new object[] { "Limonata", "32", "₺2.560" });
            gridsistem.Rows.Add(new object[] { "Arayüz", "Windows Forms", "Tasarım" });
            gridsistem.Rows.Add(new object[] { "Veritabanı", "SQL Server", "Bağlı değil" });
            gridsistem.Rows.Add(new object[] { "Fiş yazıcısı", "Termal yazıcı", "Bağlı değil" });
            gridhata.Rows.Add(new object[] { "16:04:32", "INFO", "Adisyon #1043 ödeme ekranı açıldı." });
            gridhata.Rows.Add(new object[] { "16:03:18", "WARN", "Stok eşiği aşıldı: Tavuk göğsü." });
            gridhata.Rows.Add(new object[] { "15:58:04", "ERROR", "Yazıcı önizlemesi: cihaz bulunamadı." });
            gridislem.Rows.Add(new object[] { "16:04:32", "INFO", "Adisyon #1043 ödeme ekranı açıldı." });
            gridislem.Rows.Add(new object[] { "16:03:18", "WARN", "Stok eşiği aşıldı: Tavuk göğsü." });
            gridislem.Rows.Add(new object[] { "15:58:04", "ERROR", "Yazıcı önizlemesi: cihaz bulunamadı." });
            billGridmasalar.Rows.Add(new object[] { "2 × Izgara tavuk", "₺560" });
            billGridmasalar.Rows.Add(new object[] { "1 × Mantarlı makarna", "₺240" });
            billGridmasalar.Rows.Add(new object[] { "2 × Mevsim salata", "₺280" });
            billGridadisyon.Rows.Add(new object[] { "2 × Izgara tavuk", "₺560" });
            billGridadisyon.Rows.Add(new object[] { "1 × Mantarlı makarna", "₺240" });
            billGridadisyon.Rows.Add(new object[] { "2 × Mevsim salata", "₺280" });
        }
        // Bunlar yetkilendirme değil, tasarım önizlemesi geçişleridir.
        private void Role_Click(object sender, EventArgs e)
        { ShowRole(Convert.ToString(((Button)sender).Tag)); }
        private void ShowRole(string role)
        {
            currentRole = role;
            navTitle.Text = role.ToUpper(tr) + " PANELİ";
            navmasalar.Visible = role == "Garson";
            navmenu.Visible = role == "Garson";
            navmutfak.Visible = role == "Garson";
            navrezervasyon.Visible = role == "Garson";
            navadisyon.Visible = role == "Kasiyer";
            navtahsilat.Visible = role == "Kasiyer";
            navkasa.Visible = role == "Kasiyer";
            navozet.Visible = role == "Müdür";
            navstok.Visible = role == "Müdür";
            navmenyon.Visible = role == "Müdür";
            navpersonel.Visible = role == "Müdür";
            navrapor.Visible = role == "Müdür";
            navsistem.Visible = role == "Developer";
            navhata.Visible = role == "Developer";
            navislem.Visible = role == "Developer";
            navtest.Visible = role == "Developer";
            Button[] roles = { role0, role1, role2, role3 };
            foreach (Button b in roles)
                b.FlatAppearance.BorderSize = Convert.ToString(b.Tag) == role ? 2 : 0;
            foreach (Button b in roles) b.FlatAppearance.BorderColor = Color.FromArgb(22, 32, 51);
            string first = role == "Garson" ? "masalar" : role == "Kasiyer" ? "adisyon" : role == "Müdür" ? "ozet" : "sistem";
            ShowPage(first);
        }
        private void Nav_Click(object sender, EventArgs e)
        { ShowPage(Convert.ToString(((Button)sender).Tag)); }
        private void ShowPage(string key)
        {
            content.SuspendLayout();
            foreach (Control c in content.Controls) c.Visible = c.Name == "page" + key;
            Control[] found = content.Controls.Find("page" + key, false);
            if (found.Length > 0) found[0].BringToFront();
            foreach (Control c in sidebar.Controls)
            {
                Button b = c as Button;
                if (b != null) b.BackColor = Convert.ToString(b.Tag) == key ? Color.FromArgb(0, 141, 151) : Color.FromArgb(22, 32, 51);
            }
            content.ResumeLayout(true);
            footer.Text = "   " + currentRole + " / " + key + "     •     ARAYÜZ ÖNİZLEMESİ     •     Veriler kaydedilmez";
        }
        private void Table_Click(object sender, EventArgs e)
        {
            selectedTable = Convert.ToInt32(((Button)sender).Tag);
            UpdateBill();
        }
        private void UpdateBill()
        {
            int n = selectedTable;
            int amount = n == 2 ? 640 : n == 4 ? 1080 : n == 6 ? 420 : n == 8 ? 875 : n == 11 ? 560 : 0;
            string status = n == 3 || n == 9 ? "REZERVE" : amount == 0 ? "BOŞ" : "DOLU";
            billTitlemasalar.Text = billTitleadisyon.Text = "Masa " + n.ToString("00");
            billStatusmasalar.Text = billStatusadisyon.Text = (n <= 6 ? "SALON" : "BAHÇE") + "  •  " + status;
            billTotalmasalar.Text = billTotaladisyon.Text = amount.ToString("C0", tr);
            foreach (DataGridView g in new[] { billGridmasalar, billGridadisyon })
            {
                g.Rows.Clear();
                if (n == 4)
                {
                    g.Rows.Add("2 × Izgara tavuk", "₺560");
                    g.Rows.Add("1 × Mantarlı makarna", "₺240");
                    g.Rows.Add("2 × Mevsim salata", "₺280");
                }
                else if (amount > 0) g.Rows.Add("Örnek masa siparişi", amount.ToString("C0", tr));
            }
            UpdateMenuSubtitle();
        }
        private void UpdateMenuSubtitle()
        { submenu.Text = "Masa " + selectedTable.ToString("00") + " için ürün seçimi · Örnek menü"; }
        private void Area_Changed(object sender, EventArgs e)
        {
            ComboBox box = (ComboBox)sender;
            FlowLayoutPanel tiles = box == areamasalar ? tablesmasalar : tablesadisyon;
            foreach (Control tile in tiles.Controls)
            {
                int n = Convert.ToInt32(tile.Tag);
                tile.Visible = box.SelectedIndex == 0 || (box.SelectedIndex == 1 ? n <= 6 : n > 6);
            }
        }
        private void Search_Changed(object sender, EventArgs e)
        {
            TextBox search = (TextBox)sender;
            FlowLayoutPanel products = search == searchmenu ? productsmenu : productsmenyon;
            foreach (Control card in products.Controls)
                card.Visible = tr.CompareInfo.IndexOf(Convert.ToString(card.Tag), search.Text, CompareOptions.IgnoreCase) >= 0;
        }
        private void LogFilter_Changed(object sender, EventArgs e)
        {
            ComboBox box = (ComboBox)sender;
            DataGridView g = box == levelhata ? gridhata : gridislem;
            // Currency manager is not involved: these are unbound example rows.
            g.CurrentCell = null;
            foreach (DataGridViewRow row in g.Rows)
                row.Visible = box.SelectedIndex == 0 || Convert.ToString(row.Cells[1].Value) == Convert.ToString(box.SelectedItem);
        }
        private void Report_Click(object sender, EventArgs e)
        {
            int factor = reportPeriod.SelectedIndex == 0 ? 1 : reportPeriod.SelectedIndex == 1 ? 6 : 24;
            gridrapor.Rows.Clear();
            if (reportType.SelectedIndex == 0)
            {
                gridrapor.Columns[0].HeaderText = "Ürün";
                gridrapor.Columns[1].HeaderText = "Adet";
                gridrapor.Rows.Add("Izgara tavuk", 18 * factor, (5040 * factor).ToString("C0", tr));
                gridrapor.Rows.Add("Mantarlı makarna", 15 * factor, (3600 * factor).ToString("C0", tr));
                gridrapor.Rows.Add("Limonata", 32 * factor, (2560 * factor).ToString("C0", tr));
            }
            else
            {
                gridrapor.Columns[0].HeaderText = "Ödeme yöntemi";
                gridrapor.Columns[1].HeaderText = "İşlem";
                gridrapor.Rows.Add("Nakit", 12 * factor, (6250 * factor).ToString("C0", tr));
                gridrapor.Rows.Add("Banka kartı", 20 * factor, (12200 * factor).ToString("C0", tr));
            }
        }
        private void Preview_Click(object sender, EventArgs e)
        {
            Button b = (Button)sender;
            MessageBox.Show(this, b.Text + "\n\nBu düğme tasarım önizlemesidir. Veri kaydedilmez.", "RestoPanel · Arayüz", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        private void Action_Click(object sender, EventArgs e)
        {
            string action = Convert.ToString(((Button)sender).Tag);
            if (action == "menu") { ShowPage("menu"); return; }
            if (action == "empty") { selectedTable = 1; UpdateBill(); ShowRole("Garson"); return; }
            if (action == "error")
            {
                MessageBox.Show(this, "Fiş yazıcısı bulunamadı.\n\nÖrnek hata: PRINTER_NOT_FOUND", "Tanılama önizlemesi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (action == "pay" && selectedTable != 2 && selectedTable != 4 && selectedTable != 6 && selectedTable != 8 && selectedTable != 11)
            {
                MessageBox.Show(this, "Ödeme için açık adisyonu olan bir masa seçin.", "Ödeme önizlemesi");
                return;
            }
            using (Form dialog = new Form())
            {
                dialog.Text = action == "pay" ? "Ödeme al · Masa " + selectedTable : action == "receipt" ? "Adisyon önizlemesi" : "Masa işlemleri";
                dialog.ClientSize = new Size(390, 270);
                dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
                dialog.StartPosition = FormStartPosition.CenterParent;
                dialog.MaximizeBox = false; dialog.MinimizeBox = false;
                dialog.Font = Font; dialog.BackColor = Color.White;
                Label title = new Label { Text = dialog.Text, Location = new Point(24, 20), Size = new Size(344, 34), Font = new Font("Segoe UI", 16F, FontStyle.Bold) };
                Label total = new Label { Text = "Toplam: " + billTotalmasalar.Text, Location = new Point(24, 70), Size = new Size(340, 30), ForeColor = Color.FromArgb(0, 141, 151), Font = new Font("Segoe UI", 14F, FontStyle.Bold) };
                ComboBox choices = new ComboBox { Location = new Point(24, 120), Width = 340, DropDownStyle = ComboBoxStyle.DropDownList };
                choices.Items.AddRange(action == "pay" ? new object[] { "Banka kartı", "Nakit", "Parçalı ödeme" } : action == "receipt" ? new object[] { "Örnek belge · Mali değeri yoktur" } : new object[] { "Masa taşı", "Masaları birleştir", "Masa notu" });
                choices.SelectedIndex = 0;
                Button close = new Button { Text = "Kapat", DialogResult = DialogResult.Cancel, Location = new Point(24, 205), Size = new Size(110, 36), FlatStyle = FlatStyle.Flat };
                Button preview = new Button { Text = "Önizle", Location = new Point(244, 205), Size = new Size(120, 36), BackColor = Color.FromArgb(0, 141, 151), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
                preview.Click += delegate { MessageBox.Show(dialog, "Seçim: " + choices.Text + "\nYalnızca arayüz önizlemesidir; işlem kaydedilmedi.", "Önizleme"); };
                dialog.Controls.AddRange(new Control[] { title, total, choices, close, preview });
                dialog.CancelButton = close;
                dialog.ShowDialog(this);
            }
        }
    }
}
