using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FairControlManagement.Models
{

    [Table("FCM_DOWNLOADTEXT_ITEM")]
    public class DownloadSalesItem
    {
        [Key]
        public int ITEM_ID { get; set; }

        public string BOOK_NO { get; set; }
        public string BILL_NO { get; set; }
        public int LINE_ITEM { get; set; }
        public DateTime BILL_DATE { get; set; }
        public string PLANT { get; set; }

        public string STGE_LOC { get; set; }

        public string ITEM_SKU { get; set; }
        public float QTY { get; set; }
        public float NET_PRICE_EXCVAT { get; set; }

        public string SALES_NO { get; set; }

        public int HEAD_ID { get; set; }

        [ForeignKey("HAED_ID")]
        public DownloadSalesHeader DownloadSalesHeader { get; set; }

    }
}
