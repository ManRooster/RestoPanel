using System;
using System.Globalization;
using RestoPanel.Enums;

namespace RestoPanel.Models
{
    public class CashPayment : Payment
    {
        public decimal ReceivedAmount { get; }
        public override PaymentMethod Method => PaymentMethod.Cash;

        public CashPayment(int id, int billId, int cashierId,
                           decimal amount, decimal receivedAmount)
            : base(id, billId, cashierId, amount)
        {
            if (receivedAmount < amount)
                throw new ArgumentOutOfRangeException(nameof(receivedAmount),
                    "Alınan nakit, ödeme tutarından az olamaz.");

            ReceivedAmount = receivedAmount;
        }

        public override string GetMethodName() => "Nakit";

        public decimal CalculateChange() => ReceivedAmount - Amount;

        public override string GetReceiptSummary()
        {
            CultureInfo tr = CultureInfo.GetCultureInfo("tr-TR");
            return base.GetReceiptSummary() + "\nAlınan: " +
                ReceivedAmount.ToString("C2", tr) + " | Para üstü: " +
                CalculateChange().ToString("C2", tr);
        }
    }
}
