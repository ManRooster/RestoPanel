using System.Security.Cryptography;
using System.Text;
using RestoPanel.Core;
using RestoPanel.Infrastructure;
using RestoPanel.UI;
namespace RestoPanel
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");
            System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");
            ApplicationConfiguration.Initialize();
            try
            {
                bool demo = args.Contains("--demo");
                string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RestoPanel", demo ? "demo" : "data");
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i] == "--data-dir" && i + 1 < args.Length) root = Path.GetFullPath(args[++i]);
                    else if (args[i] != "--demo") throw new ArgumentException("Kullanım: Administration_System.exe [--demo] [--data-dir klasör]");
                }
                Directory.CreateDirectory(root);
                AppDiagnostics.DirectoryPath = Path.Combine(root, "logs");
                Application.ThreadException += (_, e) => { AppDiagnostics.Record(e.Exception); MessageBox.Show("İşlem tamamlanamadı. Verileri F5 ile yenileyip tekrar deneyin.", "RestoPanel", MessageBoxButtons.OK, MessageBoxIcon.Error); };
                AppDomain.CurrentDomain.UnhandledException += (_, e) => { if (e.ExceptionObject is Exception ex) AppDiagnostics.Record(ex); };
                string database = Path.Combine(root, demo ? "restopanel-demo.db" : "restopanel.db");
                string mutexName = "Local\\RestoPanel-" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(database.ToUpperInvariant())))[..20];
                using Mutex mutex = new(false, mutexName);
                bool acquired;
                try { acquired = mutex.WaitOne(0); } catch (AbandonedMutexException) { acquired = true; }
                if (!acquired) { MessageBox.Show("Bu çalışma alanı zaten açık.", "RestoPanel"); return; }
                try
                {
                    SqliteRestaurantStore store = new(database);
                    if (demo) DemoData.Initialize(store);
                    RestaurantService service = new(store);
                    while (true)
                    {
                        using LoginForm login = new(service, demo);
                        if (login.ShowDialog() != DialogResult.OK) break;
                        using Form1 main = new(service, database, demo);
                        Application.Run(main);
                        service.Logout();
                        if (!main.RequestedLogout) break;
                    }
                }
                finally { mutex.ReleaseMutex(); }
            }
            catch (Exception ex)
            {
                AppDiagnostics.Record(ex);
                MessageBox.Show("Uygulama başlatılamadı. Veri klasörünün yazılabilir olduğundan ve aynı klasörün başka bir uygulama tarafından kullanılmadığından emin olun.\n\n" + ex.Message, "RestoPanel", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Environment.ExitCode = 1;
            }
        }
    }
}
