#nullable disable
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FairControlManagement.Models
{

    [Table("FCM_SALES_CONSIGN_PRINT_HEADER")]
    public class SalesConsignPrintHeader
    {
        [Key]
        public string SALES_NO { get; set; }

        public string DELIVERY_NO { get; set; }
        public string SALES_ORG { get; set; }
        public string DISTR_CHAN { get; set; }
        public string DIVISION { get; set; }
        public string SOLD_TO { get; set; }
        public string PO_NUMBER { get; set; }
        public DateTime? DOC_DATE { get; set; }

        public float TOT_REQ_QTY { get; set; }
        public float TOT_DELIVERY_QTY { get; set; }
        public float TOT_NET_VALUE { get; set; }
        public float TOT_VAT_VALUE { get; set; }

        public string MMTYPE { get; set; }
        public float MOV_PR { get; set; }
        public DateTime? CREATE_ON { get; set; }
        public string CREATE_BY { get; set; }
        public string FAIR_STM_CODE { get; set; }
        public int? FAIR_ID { get; set; }

        public float TOT_DLV_QTY { get; set; }

        public string FAIR_NAME { get; set; }
        public float TOT_ISSUE_QTY { get; set; }
        public float TOT_BAL_QTY { get; set; }

        public float TOT_PICKUP_QTY { get; set; }
    }
}
