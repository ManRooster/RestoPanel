using System;
using RestoPanel.Enums;

namespace RestoPanel.Models
{
    public class RestaurantTable
    {
        public int Id { get; set; }
        public int TableNumber { get; set; }
        public int Capacity { get; set; }
        public string Area { get; set; }
        public TableStatus Status { get; set; }

        public RestaurantTable(int id, int tableNumber, int capacity, string area)
        {
            if (tableNumber <= 0)
                throw new ArgumentOutOfRangeException("tableNumber", "Masa numarası pozitif olmalı.");
            if (capacity <= 0)
                throw new ArgumentOutOfRangeException("capacity", "Kapasite pozitif olmalı.");
            if (string.IsNullOrWhiteSpace(area))
                throw new ArgumentException("Bölüm boş olamaz.", "area");

            Id = id;
            TableNumber = tableNumber;
            Capacity = capacity;
            Area = area.Trim();
            Status = TableStatus.Available;
        }
    }
}
