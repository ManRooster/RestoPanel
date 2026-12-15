using System;

namespace RestoPanel.Models
{
    public class SystemLog
    {
        public int Id { get; set; }
        public int? UserId { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Level { get; set; }
        public string Message { get; set; }
        public string ErrorDetails { get; set; }

        public SystemLog(int id, string level, string message,
                         int? userId = null, string errorDetails = "")
        {
            if (string.IsNullOrWhiteSpace(level))
                throw new ArgumentException("Kayıt seviyesi boş olamaz.", "level");
            if (string.IsNullOrWhiteSpace(message))
                throw new ArgumentException("Kayıt mesajı boş olamaz.", "message");

            Id = id;
            UserId = userId;
            CreatedAt = DateTime.Now;
            Level = level.Trim();
            Message = message;
            ErrorDetails = errorDetails ?? "";
        }
    }
}
