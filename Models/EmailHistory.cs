using System;
using System.ComponentModel.DataAnnotations;

namespace TesthousApp.Models
{
    public class EmailHistory
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(255)]
        public string RecipientEmail { get; set; }

        [MaxLength(255)]
        public string Subject { get; set; }

        [MaxLength(1000)]
        public string Body { get; set; }

        [MaxLength(500)]
        public string AttachmentPath { get; set; }

        public bool SentSuccessfully { get; set; }

        [MaxLength(500)]
        public string ErrorMessage { get; set; }

        public DateTime SentAt { get; set; } = DateTime.Now;
    }
}
