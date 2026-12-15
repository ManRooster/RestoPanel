using RestoPanel.Enums;

namespace RestoPanel.Interfaces
{
    public interface IPayment
    {
        decimal Amount { get; }
        PaymentMethod Method { get; }
        string GetMethodName();
        string GetReceiptSummary();
    }
}
