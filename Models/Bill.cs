using System;
using System.Collections.Generic;
using RestoPanel.Enums;

namespace RestoPanel.Models
{
    public class Bill
    {
        public int Id { get; set; }
        public int TableId { get; set; }
        public int WaiterId { get; set; }
        public DateTime OpenedAt { get; set; }
        public DateTime? ClosedAt { get; set; }
        public bool IsClosed { get; set; }
        public List<OrderItem> Items { get; private set; }
        public List<Payment> Payments { get; private set; }

        public Bill(int id, int tableId, int waiterId)
        {
            Id = id;
            TableId = tableId;
            WaiterId = waiterId;
            OpenedAt = DateTime.Now;
            ClosedAt = null;
            IsClosed = false;
            Items = new List<OrderItem>();
            Payments = new List<Payment>();
        }

        public decimal CalculateTotal()
        {
            decimal total = 0m;
            foreach (OrderItem item in Items)
            {
                if (item.Status != OrderStatus.Cancelled)
                    total += item.CalculateTotal();
            }
            return total;
        }

        public decimal CalculatePaidAmount()
        {
            decimal paidAmount = 0m;
            foreach (Payment payment in Payments)
                paidAmount += payment.Amount;
            return paidAmount;
        }

        public decimal CalculateRemainingAmount()
        {
            return CalculateTotal() - CalculatePaidAmount();
        }
    }
}
