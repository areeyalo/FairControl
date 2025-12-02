#nullable disable
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FairControlManagement.Models
{


    [Table("FCM_SALES_CONSIGN_PRINT_ITEM")]
    public class SalesConsignPrintItems
    {
        [Key]
        public string SALES_NO { get; set; }

        [Key]
        public int SALES_ITEM { get; set; }

        [Key]
        public string DELIVERY_NO { get; set; }
        public string MATERIAL { get; set; }
        public float? REQ_QTY { get; set; }
        public float? NET_PRICE { get; set; }
        public float? NET_VALUE { get; set; }
        public float? VAT_VALUE { get; set; }
        public string MMTYPE { get; set; }
        public float? MOV_PR { get; set; }
        public string PLANT { get; set; }
        public string SHIP_POINT { get; set; }
        public string STGE_LOC { get; set; }
        public float? DLV_QTY { get; set; }
        public string SALES_UNIT { get; set; }
        public string BASE_UOM { get; set; }
        public string PROFIT_CTR { get; set; }
        public string ACCT_ASSGT { get; set; }
        public string CREATED_BY { get; set; }
        public string BUILDING { get; set; }
        public string FLOOR { get; set; }
        public float? RETAIL_PRICE { get; set; }
        public float? RETAIL_PRICE_INCVAT { get; set; }
        public float? NETPRICE_INCVAT { get; set; }
        public string MATERIAL_GROUP { get; set; }
        public float? STPRS { get; set; }
        public string PICK_LOC { get; set; }
        public float? ISSUE_QTY { get; set; }
        public float? PICKUP_QTY { get; set; }
        public float? BAL_QTY { get; set; }

        public string? PRD_BUS { get; set; }
        public string? PRD_BUS_DESC { get; set; }


    }
}
