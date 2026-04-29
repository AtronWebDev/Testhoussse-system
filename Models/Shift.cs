using System;
using System.ComponentModel.DataAnnotations;

namespace TesthousApp.Models
{
    public class Shift
    {
        [Key]
        [MaxLength(100)]
        public string ShiftName { get; set; }

        [Required]
        public TimeSpan StartTime { get; set; }

        [Required]
        public TimeSpan EndTime { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
