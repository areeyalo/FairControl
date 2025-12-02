#nullable disable
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FairControlManagement.Models
{


    [Table("FCM_ORDER_DETAIL")]
    public class ImportOrderFile
    {
        [Key]
        public int ORD_DETAIL_ID { get; set; }
        public string? BOOK_NO { get; set; }
        public string? BILL_NO { get; set; }
        public string FILE_NAME { get; set; }
        public int LINE_ITEM { get; set; }
        public DateTime? BILL_DATE { get; set; }
        public int? TOTAL_QTY { get; set; }
        public string? ITEM_SKU { get; set; }
        public decimal PRICE_BEF_DIS_INCVAT { get; set; }
        public decimal NETPRICE_INCVAT { get; set; }
        public decimal? AMOUNT_INVAT { get; set; }
        public decimal? DISCOUNT { get; set; }
        public decimal? NETAMOUNT_INCVAT { get; set; }
        public string? EMP_ID { get; set; }
        public string? DOCUMENT { get; set; }
        public string? BILL_STATUS { get; set; }
        public string? FLAG_DEL { get; set; }

        public int FILE_ID { get; set; }

        [ForeignKey("FILE_ID")]
        public UploadsFile UploadsFile { get; set; }
    }



}
