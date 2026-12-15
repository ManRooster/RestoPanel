using System;

namespace RestoPanel.Models
{
    public class Product
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Category { get; set; }
        public decimal Price { get; set; }
        public bool IsAvailable { get; set; }
        public int StockQuantity { get; set; }
        public int LowStockThreshold { get; set; } = 5;

        // Sınıfla aynı adı taşır ve dönüş tipi yoktur.
        public Product(int id, string name, string category, decimal price)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Ürün adı boş olamaz.", "name");
            if (string.IsNullOrWhiteSpace(category))
                throw new ArgumentException("Kategori boş olamaz.", "category");
            if (price < 0m)
                throw new ArgumentOutOfRangeException("price", "Fiyat negatif olamaz.");

            Id = id;
            Name = name.Trim();
            Category = category.Trim();
            Price = price;
            IsAvailable = true;
        }
    }
}
