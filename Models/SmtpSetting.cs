using System;
using System.ComponentModel.DataAnnotations;

namespace TesthousApp.Models
{
    public class SmtpSetting
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string SmtpServer { get; set; }

        [Required]
        public int SmtpPort { get; set; }

        [Required]
        [MaxLength(255)]
        public string FromEmail { get; set; }

        [Required]
        [MaxLength(255)]
        public string FromName { get; set; }

        [MaxLength(255)]
        public string Username { get; set; }

        [MaxLength(255)]
        public string Password { get; set; }

        public bool EnableSSL { get; set; }

        public DateTime UpdatedAt { get; set; } = DateTime.Now;
    }
}
