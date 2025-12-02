#nullable disable
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FairControlManagement.Models
{

    [Table("FCM_ORDER_HEAD")]
    public class ImportTotalFile
    {
        [Key]
        public int ORD_HEAD_ID { get; set; }
        public string? BOOK_NO { get; set; }
        public string? BILL_NO { get; set; }
        public string FILE_NAME { get; set; }
        public DateTime? BILL_DATE { get; set; }
        public int? TOTAL_QTY { get; set; }
        public decimal? TOTAL_AMT_INCVAT { get; set; }
        public decimal? TOTAL_NETAMT_INCVAT { get; set; }
        public decimal? CUST_PAY_AMT { get; set; }
        public string? CASHSHIRE_NAME { get; set; }
        public string? PAYMENT_TYPE { get; set; }
        public int? CREDITCARD_NO { get; set; }
        public string? COMPANY { get; set; }
        public string? EMP_ID { get; set; }
        public string? BILL_TAX_ID { get; set; }
        public string? BILL_STATUS { get; set; }

        public string? FLAG_DEL { get; set; }

        public int FILE_ID { get; set; }

        [ForeignKey("FILE_ID")]
        public UploadsFile UploadsFile { get; set; }
    }
}
