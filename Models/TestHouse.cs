using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TesthousApp.Models
{
    [Table("TestHouses")]
    public class TestHouse
    {
        [Key]
        public int Id { get; set; }

        [Column("ordernumber")]
        [MaxLength(100)]
        [ForeignKey(nameof(SecondReading))]
        public string OrderNumber { get; set; }

        [Column("productcode")]
        public string ProductCode { get; set; }

        [Column("size")]
        public string Size { get; set; }

        [Column("length")]
        public string Length { get; set; }

        [Column("productreportnumber")]
        public string ProductReportNumber { get; set; }

        [Column("location")]
        public string Location { get; set; }

        [Column("drumnumber")]
        public string DrumNumber { get; set; }

        [Column("mrnnumber")]
        public string MrnNumber { get; set; }

        [Column("mass")]
        public double? Mass { get; set; }

        [Column("transactiondate")]
        public DateTime TransactionDate { get; set; }

        [Column("transactiontime")]
        public string TransactionTime { get; set; }

        [Column("firstreadingmass")]
        public double? FirstReadingMass { get; set; }

        [Column("netmass")]
        public double? NetMass { get; set; }

        [Column("weighmode")]
        public string WeighMode { get; set; }

        [Column("userid")]
        public string UserId { get; set; }

        [Column("shiftname")]
        [MaxLength(100)]
        public string ShiftName { get; set; }

        [Column("transactionnumber")]
        [MaxLength(50)]
        public string TransactionNumber { get; set; }

        [Column("qty")]
        [MaxLength(50)]
        public string Qty { get; set; }

        [Column("unit")]
        [MaxLength(50)]
        public string Unit { get; set; }

        [Column("prodspec")]
        [MaxLength(100)]
        public string ProdSpec { get; set; }

        [Column("istransfered")]
        public bool IsTransfered { get; set; }

        [Column("transferid")]
        public Guid? TransferId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        // Navigation property
        public virtual SecondReading SecondReading { get; set; }
        public virtual Transfer TransferSummary { get; set; }
    }
}
