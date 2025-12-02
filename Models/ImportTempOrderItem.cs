#nullable disable
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FairControlManagement.Models
{

    [Table("FCM_TEMP_ORDER_DETAIL_ITEM")]
    public class ImportTempOrderItem
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ORDER_ITEM_ID { get; set; }
        public string BOOK_NO { get; set; }
        public string BILL_NO { get; set; }
        public int LINE_ITEM { get; set; }
        public int QTY { get; set; }
        public decimal PRICE_BEF_DIS_INCVAT { get; set; }
        public decimal PRICE_BEF_DIS_EXCVAT { get; set; }
        public decimal NET_PRICE_INCVAT { get; set; }
        public decimal NET_PRICE_EXCVAT { get; set; }
        public decimal VAT_AMT { get; set; }
        public decimal ADJUST_VAT { get; set; }
        public decimal NEW_ADJUST_VAT { get; set; }
        public decimal NEW_VAT_AMT { get; set; }
        public decimal NEW_NET_PRICE_EXCVAT { get; set; }
        public int? ORD_DETAIL_ID { get; set; }
        public string FLAG_DEL { get; set; }

        [ForeignKey("ORD_DETAIL_ID")]
        public ImportOrderFile ImportOrderFile { get; set; }

    }
}
