using System;
using System.Globalization;
using RestoPanel.Enums;
using RestoPanel.Interfaces;

namespace RestoPanel.Models
{
    public abstract class Payment : IPayment
    {
        public int Id { get; set; }
        public int BillId { get; set; }
        public int CashierId { get; set; }
        public decimal Amount { get; }
        public abstract PaymentMethod Method { get; }
        public DateTime PaidAt { get; set; }
        public string Reference { get; set; } = "";

        protected Payment(int id, int billId, int cashierId, decimal amount)
        {
            if (amount <= 0m)
                throw new ArgumentOutOfRangeException("amount", "Ödeme tutarı pozitif olmalı.");

            Id = id;
            BillId = billId;
            CashierId = cashierId;
            Amount = amount;
            PaidAt = DateTime.Now;
        }

        public abstract string GetMethodName();

        public virtual string GetReceiptSummary()
        {
            return "Adisyon #" + BillId + " | " + GetMethodName() + ": " +
                Amount.ToString("C2", CultureInfo.GetCultureInfo("tr-TR"));
        }
    }
}
