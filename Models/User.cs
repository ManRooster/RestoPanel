using System;
using RestoPanel.Enums;

namespace RestoPanel.Models
{
    public class User
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string Username { get; set; }
        public string PasswordHash { get; set; }
        public UserRole Role { get; set; }
        public bool IsActive { get; set; }
        public bool MustChangePassword { get; set; }
        public int FailedLoginAttempts { get; set; }
        public DateTime? LockedUntil { get; set; }

        public User(int id, string fullName, string username,
                    string passwordHash, UserRole role)
        {
            if (string.IsNullOrWhiteSpace(fullName))
                throw new ArgumentException("Ad soyad boş olamaz.", "fullName");
            if (string.IsNullOrWhiteSpace(username))
                throw new ArgumentException("Kullanıcı adı boş olamaz.", "username");
            if (string.IsNullOrWhiteSpace(passwordHash))
                throw new ArgumentException("Şifre özeti boş olamaz.", "passwordHash");

            Id = id;
            FullName = fullName.Trim();
            Username = username.Trim();
            PasswordHash = passwordHash;
            Role = role;
            IsActive = true;
        }
    }
}
