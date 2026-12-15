using RestoPanel.Models;

namespace RestoPanel.Core;

public sealed class RestaurantState
{
    public int Version { get; set; }
    public List<User> Users { get; } = [];
    public List<Product> Products { get; } = [];
    public List<RestaurantTable> Tables { get; } = [];
    public List<Bill> Bills { get; } = [];
    public List<Reservation> Reservations { get; } = [];
    public List<StockMovement> StockMovements { get; } = [];
    public List<SystemLog> Logs { get; } = [];
}

public sealed class Reservation
{
    public int Id { get; set; }
    public int TableId { get; set; }
    public string GuestName { get; set; } = "";
    public string Phone { get; set; } = "";
    public int GuestCount { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public string Status { get; set; } = "Confirmed";
}

public sealed class StockMovement
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public string Kind { get; set; } = "";
    public string Note { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public sealed record ReportRow(string Name, int Count, decimal Amount);
public sealed record PaymentReceipt(int BillId, decimal Remaining, IReadOnlyList<Payment> Payments);

public sealed class BusinessException(string message) : Exception(message);
public sealed class ConcurrencyException() : Exception("Veriler başka bir işlemde değişti. Ekranı yenileyip tekrar deneyin.");
