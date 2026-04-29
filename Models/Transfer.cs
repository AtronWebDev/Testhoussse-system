using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TesthousApp.Models
{
    public class Transfer
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string OrderName { get; set; }

        [MaxLength(50)]
        public string TransactionNumber { get; set; }

        [MaxLength(100)]
        public string Shift { get; set; }

        [MaxLength(50)]
        [NotMapped]
        public string ProdCode { get; set; }

        [MaxLength(50)]
        [NotMapped]
        public string DrumNo { get; set; }

        [MaxLength(50)]
        [NotMapped]
        public string Qty { get; set; }

        [MaxLength(50)]
        [NotMapped]
        public string Unit { get; set; }

        [MaxLength(50)]
        [NotMapped]
        public string Gross { get; set; }

        [MaxLength(50)]
        [NotMapped]
        public string Tare { get; set; }

        [MaxLength(50)]
        [NotMapped]
        public string Nett { get; set; }

        [MaxLength(100)]
        [NotMapped]
        public string ProdSpec { get; set; }

        [Required]
        public string TransferDate { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
