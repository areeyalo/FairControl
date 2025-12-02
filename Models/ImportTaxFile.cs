#nullable disable
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FairControlManagement.Models
{

    [Table("FCM_ORDER_TAX")]
    public class ImportTaxFile
    {
        [Key]
        public int ORD_TAX_ID { get; set; }
        public string? BOOK_NO { get; set; }
        public string? BILL_NO { get; set; }
        public DateTime? BILL_DATE { get; set; }
        public string? BILL_TAX_ID { get; set; }
        public string? CUSTOMER_ID_CARD { get; set; }
        public string FILE_NAME { get; set; }
        public string? EMP_ID { get; set; }
        public decimal? TOTAL_NETAMT_INCVAT { get; set; }
        public decimal? VAT_AMT { get; set; }
        public decimal? TOTAL_NETAMT_EXCVAT { get; set; }
        public int? TOTAL_QTY { get; set; }
        public string? CUST_TEL { get; set; }
        public string? CUST_NAME { get; set; }
        public string? CUST_ADDR { get; set; }
        public string? CUST_POST { get; set; }
        public string? FLAG_DEL { get; set; }

        public int FILE_ID { get; set; }

        [ForeignKey("FILE_ID")]
        public UploadsFile UploadsFile { get; set; }

    }


}
