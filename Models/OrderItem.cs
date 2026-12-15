using System;
using RestoPanel.Enums;

namespace RestoPanel.Models
{
    public class OrderItem
    {
        public int Id { get; set; }
        public int BillId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public string Note { get; set; }
        public OrderStatus Status { get; set; }

        public OrderItem(int id, int billId, Product product,
                         int quantity, string note = "")
        {
            if (product == null)
                throw new ArgumentNullException("product");
            if (quantity <= 0)
                throw new ArgumentOutOfRangeException("quantity", "Adet pozitif olmalı.");
            if (product.Price < 0m)
                throw new ArgumentException("Ürün fiyatı negatif olamaz.", "product");

            Id = id;
            BillId = billId;
            ProductId = product.Id;
            ProductName = product.Name;
            Quantity = quantity;
            // Ürünün o andaki fiyatını kopyalar; sonraki fiyat değişikliği etkilemez.
            UnitPrice = product.Price;
            Note = note ?? "";
            Status = OrderStatus.Pending;
        }

        public decimal CalculateTotal()
        {
            return Quantity * UnitPrice;
        }
    }
}
