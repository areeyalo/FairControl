using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FairControlManagement.Models
{



    [Table("FCM_DOWNLOADTEXT_HEADER")]
    public class DownloadSalesHeader
    {
        [Key]
        public int HEAD_ID { get; set; }

        public string FAIR_ID { get; set; }
        public string SALES_NO { get; set; }
        public int TOT_QTY { get; set; }
        public decimal TOT_NET_PRICE_EXCVAT { get; set; }
        public string CREATED_BY { get; set; }
        public string FAIR_STATEMENT_CODE { get; set; }
        public string CUST_ID { get; set; }

        public DateTime CREATE_ON { get; set; }
        public decimal TOT_NET_PRICE_INCVAT { get; set; }
        public decimal TOT_VAT { get; set; }

        public string BOOK_NO { get; set; }


    }
}
