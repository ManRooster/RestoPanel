using RestoPanel.Enums;

namespace RestoPanel.Models
{
    // KALITIM: Aynı temel sınıftan türeyen ikinci ödeme türü.
    public class CardPayment : Payment
    {
        public override PaymentMethod Method => PaymentMethod.Card;

        public CardPayment(int id, int billId, int cashierId, decimal amount)
            : base(id, billId, cashierId, amount)
        {
        }

        public override string GetMethodName() => "Banka kartı";

        // GetReceiptSummary için Payment sınıfının sanal uygulamasını kullanır.
    }
}
