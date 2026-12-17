using RestoPanel.Core;
using RestoPanel.Infrastructure;

namespace RestoPanel.UI;

internal sealed class LoginForm : Form
{
    public LoginForm(RestaurantService service, bool demo)
    {
        bool setup = service.NeedsSetup;
        Text = "RestoPanel · " + (setup ? "İlk kurulum" : "Oturum aç");
        Icon = BrandAssets.WindowIcon;
        ClientSize = new Size(960, 660); MinimumSize = new Size(960, 700); StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Background; ForeColor = Theme.Text; Font = new Font("Segoe UI", 10); AutoScaleMode = AutoScaleMode.None;
        TableLayoutPanel layout = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(24) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56));
        SurfacePanel intro = new() { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 32, 0) };
        intro.Controls.Add(new PictureBox
        {
            AccessibleName = "RestoPanel logosu",
            BackColor = Color.Transparent,
            Image = BrandAssets.Emblem,
            Location = new Point(26, 30),
            Size = new Size(68, 68),
            SizeMode = PictureBoxSizeMode.Zoom
        });
        intro.Controls.Add(new Label { Text = "RestoPanel", Font = new Font("Segoe UI", 25, FontStyle.Bold), ForeColor = Theme.Text, BackColor = Color.Transparent, Location = new Point(101, 41), AutoSize = true });
        intro.Controls.Add(new Label { Text = "Servis düzenli.\nKasa kontrol altında.", Font = new Font("Segoe UI", 18, FontStyle.Bold), ForeColor = Theme.Text, BackColor = Color.Transparent, Location = new Point(30, 128), Size = new Size(300, 142) });
        intro.Controls.Add(new Label { Text = "Masalar ve siparişler\n\nAdisyon ve parçalı tahsilat\n\nÜrün stoğu ve rezervasyonlar\n\nYerel veritabanı · İnternetsiz kullanım", ForeColor = Theme.Muted, BackColor = Color.Transparent, Location = new Point(32, 300), Size = new Size(290, 220) });
        intro.Controls.Add(new Label { Text = demo ? "DEMO · Üretim verilerinden ayrı" : "WINDOWS MASAÜSTÜ UYGULAMASI", ForeColor = Theme.Cyan, BackColor = Color.Transparent, Location = new Point(32, 548), Size = new Size(300, 32) });
        FlowLayoutPanel form = new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(8, 20, 8, 0) };
        form.Controls.Add(new Label { Text = setup ? "İlk kurulumu tamamla" : "Çalışma alanına giriş yap", Font = new Font("Segoe UI", 20, FontStyle.Bold), AutoSize = true, Margin = new Padding(0, 0, 0, 12) });
        form.Controls.Add(new Label { Text = setup ? "Kendi müdür hesabını oluştur. Veriler bu bilgisayarda saklanır." : "Personel hesabınla oturum aç.", ForeColor = Theme.Muted, Size = new Size(440, 48) });
        TextBox AddInput(string caption, bool secret = false, string value = "")
        {
            form.Controls.Add(new Label { Text = caption, ForeColor = Theme.Muted, Size = new Size(440, 24), Margin = new Padding(0, 6, 0, 0) });
            TextBox input = new() { Text = value, UseSystemPasswordChar = secret, MaxLength = secret ? 128 : 100, Width = 420, Font = new Font("Segoe UI", 12), BackColor = Theme.Surface, ForeColor = Theme.Text, Margin = new Padding(0, 0, 0, 6) };
            form.Controls.Add(input); return input;
        }
        TextBox? fullName = setup ? AddInput("Ad soyad") : null;
        TextBox username = AddInput("Kullanıcı adı", value: demo ? "manager" : "");
        TextBox password = AddInput(setup ? "Şifre (en az 10 karakter)" : "Şifre", true);
        TextBox? repeat = setup ? AddInput("Şifre tekrar", true) : null;
        Label error = new() { ForeColor = Theme.Warning, Size = new Size(440, 42), Margin = new Padding(0, 8, 0, 0) };
        form.Controls.Add(error);
        ModernButton submit = new() { Text = setup ? "Hesabı oluştur ve başla" : "Oturum aç", Size = new Size(420, 46), BackColor = Theme.Primary, ForeColor = Theme.Text, Font = new Font("Segoe UI", 11, FontStyle.Bold) };
        form.Controls.Add(submit);
        if (demo) form.Controls.Add(new Label { Text = "Demo hesaplar: manager / waiter / cashier / developer\nŞifre: " + DemoData.Password, ForeColor = Theme.Cyan, Size = new Size(440, 80), Margin = new Padding(0, 20, 0, 0) });
        else form.Controls.Add(new Label { Text = "Profil menüsünden şifreni değiştirebilirsin. Hesap yönetimi müdürün yetkisindedir.", ForeColor = Theme.Muted, Size = new Size(430, 50), Margin = new Padding(0, 16, 0, 0) });
        layout.Controls.Add(intro, 0, 0); layout.Controls.Add(form, 1, 0); Controls.Add(layout);
        AcceptButton = submit;
        submit.Click += (_, _) =>
        {
            error.Text = ""; submit.Enabled = false;
            try
            {
                if (setup)
                {
                    if (password.Text != repeat!.Text) throw new BusinessException("Şifreler eşleşmiyor.");
                    service.Setup(fullName!.Text, username.Text, password.Text);
                    setup = false;
                }
                var user = service.Login(username.Text, password.Text);
                password.Clear();
                if (user.MustChangePassword && !AccountDialogs.ChangePassword(this, service)) { service.Logout(); error.Text = "Devam etmek için şifrenizi değiştirmeniz gerekiyor."; return; }
                DialogResult = DialogResult.OK; Close();
            }
            catch (BusinessException ex) { error.Text = ex.Message; }
            catch (ConcurrencyException ex) { error.Text = ex.Message; }
            catch (Exception ex) { AppDiagnostics.Record(ex); error.Text = "Oturum açılamadı. Veritabanı erişimini kontrol edin."; }
            finally { if (!IsDisposed) submit.Enabled = true; }
        };
        Shown += (_, _) => { if (demo) password.Focus(); else username.Focus(); };
    }

    protected override void OnLoad(EventArgs e)
    {
        Scale(new SizeF(DeviceDpi / 96f, DeviceDpi / 96f));
        base.OnLoad(e);
        Rectangle area = Screen.FromControl(this).WorkingArea;
        MinimumSize = new Size(Math.Min(MinimumSize.Width, area.Width), Math.Min(MinimumSize.Height, area.Height));
        Size = new Size(Math.Min(Width, area.Width), Math.Min(Height, area.Height));
    }
}
