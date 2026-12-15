using System.Reflection;
using RestoPanel;
using RestoPanel.Core;
using RestoPanel.Infrastructure;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");
        ApplicationConfiguration.Initialize();
        string output = Path.GetFullPath(args.FirstOrDefault(a => !a.StartsWith("--")) ?? Path.Combine(Path.GetTempPath(), "RestoPanel-smoke-" + Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(output);
        try
        {
            SqliteRestaurantStore store = new(Path.Combine(output, "demo.db"));
            DemoData.Initialize(store);
            RestaurantService service = new(store);
            service.Login("manager", DemoData.Password);
            using Form1 form = new(service, store.DatabasePath, true);
            form.Show(); Application.DoEvents();
            File.WriteAllText(Path.Combine(output, "display.txt"), $"DPI={form.DeviceDpi}; form={form.Size}; workingArea={Screen.FromControl(form).WorkingArea}");
            string[] pages = ["masalar", "menu", "mutfak", "rezervasyon", "adisyon", "tahsilat", "kasa", "ozet", "stok", "menyon", "personel", "rapor", "sistem", "hata", "islem", "test"];
            foreach (string page in pages)
            {
                Invoke(form, "ShowPage", page); Application.DoEvents();
                if (form.Controls.Find("page" + page, true).SingleOrDefault() is not Panel { Visible: true }) throw new Exception("Page failed: " + page);
            }
            void Capture(string role, string page, string name)
            {
                Invoke(form, "ShowRole", role); Invoke(form, "ShowPage", page); Application.DoEvents();
                Control root = form.Controls[0];
                using Bitmap image = new(root.Width, root.Height); root.DrawToBitmap(image, new Rectangle(Point.Empty, image.Size));
                image.Save(Path.Combine(output, name + ".png"));
            }
            Capture("Müdür", "ozet", "overview");
            Capture("Garson", "masalar", "tables");
            Capture("Garson", "menu", "orders");
            Capture("Garson", "mutfak", "kitchen");
            Capture("Kasiyer", "tahsilat", "payments");
            Capture("Müdür", "stok", "stock");
            Capture("Müdür", "rapor", "reports");
            void CaptureDialog(string name, string method, params object[] parameters)
            {
                using System.Windows.Forms.Timer timer = new() { Interval = 500 };
                timer.Tick += (_, _) =>
                {
                    Form? dialog = Application.OpenForms.Cast<Form>().FirstOrDefault(f => f.GetType().Name == "EditorDialog");
                    if (dialog is null) return;
                    timer.Stop();
                    using Bitmap image = new(dialog.Width, dialog.Height);
                    dialog.DrawToBitmap(image, new Rectangle(Point.Empty, image.Size));
                    image.Save(Path.Combine(output, name + ".png"));
                    dialog.DialogResult = DialogResult.Cancel; dialog.Close();
                };
                timer.Start(); Invoke(form, method, parameters);
            }
            CaptureDialog("payment-entry", "ShowPaymentDialog");
            CaptureDialog("product-editor", "EditProduct", new object[] { null! });
            Type loginType = typeof(Form1).Assembly.GetType("RestoPanel.UI.LoginForm")!;
            using (Form login = (Form)Activator.CreateInstance(loginType, service, true)!)
            {
                login.Show(); Application.DoEvents();
                Control root = login.Controls[0];
                using Bitmap image = new(root.Width, root.Height); root.DrawToBitmap(image, new Rectangle(Point.Empty, image.Size));
                image.Save(Path.Combine(output, "login.png")); login.Close();
            }
            SqliteRestaurantStore emptyStore = new(Path.Combine(output, "first-run.db"));
            using (Form firstRun = (Form)Activator.CreateInstance(loginType, new RestaurantService(emptyStore), false)!)
            {
                firstRun.Show(); Application.DoEvents(); Control root = firstRun.Controls[0];
                using Bitmap image = new(root.Width, root.Height); root.DrawToBitmap(image, new Rectangle(Point.Empty, image.Size));
                image.Save(Path.Combine(output, "first-run.png")); firstRun.Close();
            }
            File.WriteAllText(Path.Combine(output, "smoke-result.txt"), "PASS: 16 pages rendered; payment/product dialogs and first-run/login rendered; 11 screenshots captured in isolated databases.");
            if (args.Contains("--show")) { Invoke(form, "ShowRole", "Müdür"); Application.Run(form); }
            else form.Close();
        }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(output, "smoke-error.txt"), ex.ToString());
            Environment.ExitCode = 1;
        }
    }

    private static void Invoke(Form form, string name, params object[] args) => typeof(Form1).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(form, args);
}
