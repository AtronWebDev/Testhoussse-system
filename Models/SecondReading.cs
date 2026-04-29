using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TesthousApp.Models
{
    [Table("tblSecondReading")]
    public class SecondReading
    {
        [Column("ordernumber")]
        [MaxLength(100)]
        [Key]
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
    }
}
