using RestoPanel.Core;
using RestoPanel.Enums;
using RestoPanel.Models;

namespace RestoPanel.Infrastructure;

public static class DemoData
{
    public const string Password = "RestoDemo2026!";

    public static void Initialize(SqliteRestaurantStore store)
    {
        RestaurantService service = new(store);
        if (!service.NeedsSetup) return;
        service.Setup("Demo Yönetici", "manager", Password);
        service.Login("manager", Password);
        service.CreateUser("Demo Garson", "waiter", Password, UserRole.Waiter);
        service.CreateUser("Demo Kasiyer", "cashier", Password, UserRole.Cashier);
        service.CreateUser("Demo Geliştirici", "developer", Password, UserRole.Developer);
        foreach ((string name, string category, decimal price, int stock) in new[] {
            ("Izgara tavuk", "Ana yemek", 280m, 40), ("Köri soslu tavuk", "Ana yemek", 300m, 28),
            ("Mantarlı makarna", "Makarna", 240m, 35), ("Mercimek çorbası", "Çorba", 90m, 45),
            ("Mevsim salata", "Salata", 140m, 4), ("Ev yapımı limonata", "İçecek", 80m, 60) })
            service.SaveProduct(null, name, category, price, stock, 5, true);
        service.AddOrder(4, 1, 2, "Sos ayrı");
        service.AddOrder(4, 3, 1);
        service.AddOrder(4, 5, 2);
        service.AddOrder(6, 4, 2);
        service.AddOrder(8, 2, 2);
        int paidBill = service.AddOrder(2, 1, 2);
        service.RegisterPayment(paidBill, 160m, 400m, 200m, Guid.NewGuid().ToString());
        service.AddReservation(3, "Demo Misafir", "0500 000 00 00", 4, DateTime.Now.AddHours(1));
        RestaurantState state = store.Load();
        foreach (User user in state.Users) user.MustChangePassword = false;
        store.Save(state, state.Version);
    }
}
