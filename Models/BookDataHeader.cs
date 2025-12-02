using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FairControlManagement.Models
{
    [Table("FCM_BOOK_DATA_HEADER")]
    public class BookDataHeader
    {
        [Key]
        [Column("DATA_ID")]
        public int DataId { get; set; }


        [Column("BOOK_ID")]
        [MaxLength(50)]
        public string? BookId { get; set; }


        [Column("DATA_DATE")]
        public DateTime DataDate { get; set; }


        [Column("TOTAL_AMOUNT",TypeName = "decimal(18,2)")] // matches SQL Server DECIMAL
        public decimal TotalAmount { get; set; }


        [Column("TOTAL_QTY")]
        public int TotalQty { get; set; }



        [Column("CREATED_BY")]
        [MaxLength(50)]
        public string? CreatedBy { get; set; }


        [Column("CREATED_ON")]
        public DateTime CreatedOn { get; set; } = DateTime.Now;

  

        [Column("PATH_FILE")]
        [MaxLength(1000)]
        public string? PathFile { get; set; }

    }
}
