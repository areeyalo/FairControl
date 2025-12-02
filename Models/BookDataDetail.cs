using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FairControlManagement.Models
{
    [Table("FCM_BOOK_DATA_DETAIL")]
    public class BookDataDetail
    {
        [Key]
        [Column("DETAIL_ID")]
        public int DetailId { get; set; }

        [Column("DATA_ID")]
        public int DataId { get; set; }

        [Column("PRODUCT_NAME")]
        [MaxLength(100)]
        public string? ProductName { get; set; }

        [Column("QTY")]
        public int Qty { get; set; }

        [Column("AMOUNT", TypeName = "decimal(18,2)")] // matches SQL Server DECIMAL
        public decimal Amount { get; set; }
    }
}
