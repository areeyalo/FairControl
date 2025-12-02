#nullable disable
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FairControlManagement.Models
{


    [Table("FCM_REPORT_BOOK_HEADER")]
    public class ReportBookHeader
    {
        [Key]
        public int REPORT_ID { get; set; }

        public string BOOK_ID { get; set; }
        public int FAIR_ID { get; set; }
        public int BILL_START { get; set; }
        public int BILL_END { get; set; }
        public DateTime BOOK_DATE { get; set; }
        public decimal FREE_QUANTITY { get; set; }
        public decimal SALE_QUANTITY { get; set; }
        public decimal SALE_AMOUNT { get; set; }
        public decimal NET_QUANTITY { get; set; }
        public decimal NET_AMOUNT { get; set; }
        public decimal TOTAL_CASH { get; set; }

        public decimal TOTAL_CREDIT_CARD { get; set; }
        public decimal TOTAL_QRCODE { get; set; }
        public decimal TOTAL_COUPON { get; set; }

        // public string CASHIER_NAME { get; set; }

        // public decimal TOTAL_QTY { get; set; }
        // public decimal TOTAL_AMOUNT { get; set; }

        public int TAX_TOTAL_BILL { get; set; }
        public decimal TAX_TOTAL_QTY { get; set; }
        public decimal TAX_TOTAL_AMOUNT { get; set; }

        public decimal TAX_TOTAL_VAT { get; set; }

        public string CREATED_BY { get; set; }
        public DateTime CREATED_ON { get; set; }
        public bool? FLAG_DEL { get; set; }

        public string PATH_FILE { get; set; }

        public int? CANCEL_BILL_COUNT { get; set; }

        public string? CANCEL_BILL_NO { get; set; }

        public decimal? CANCEL_TOTAL_QTY { get; set; }

        public decimal? CANCEL_TOTAL_AMOUNT { get; set; }

        public DateTime? UPDATED_ON { get; set; }

        public string? UPDATED_BY { get; set; }
    }
}
