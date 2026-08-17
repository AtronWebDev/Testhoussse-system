using System;

namespace TesthousApp.Models
{
    public class User
    {
        public string UserId { get; set; }  // e.g., "AM.a" for Atron Milanzi
        public string Username { get; set; }
        public string PasswordHash { get; set; }  // Never store plain passwords
        public string FullName { get; set; }
        public string UserRole { get; set; }
        public bool IsAdmin { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
