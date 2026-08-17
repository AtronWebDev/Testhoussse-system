using System.ComponentModel.DataAnnotations.Schema;

namespace TesthousApp.Models
{
    [Table("tblProduct")]
    public class Product
    {
        [Column("code")]
        public string ProductCode { get; set; }

        [Column("size")]
        public string Size { get; set; }

        [NotMapped]
        public string DisplayText
        {
            get
            {
                if (string.IsNullOrWhiteSpace(Size))
                    return ProductCode ?? string.Empty;

                if (string.IsNullOrWhiteSpace(ProductCode))
                    return Size ?? string.Empty;

                return $"{ProductCode} - {Size}";
            }
        }
    }
}
