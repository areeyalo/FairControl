#nullable disable
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FairControlManagement.Models
{

    [Table("FCM_FILES")]
    public class UploadsFile
    {
        [Key]
        public int FILE_ID { get; set; }
        public string FILE_NAME { get; set; }
        public string? FILE_DESC { get; set; }
        public string FILE_STATUS { get; set; }
        public DateTime? CREATED_ON { get; set; }
        public string CREATED_BY { get; set; }
        public string APPROVED_BY { get; set; }
        public int? NUM_SHEET { get; set; }
        public string FILE_PATH { get; set; }
        public decimal? TOTAL_AMT_EXCVAT { get; set; }
        public DateTime? BILL_DATE { get; set; }
        public DateTime? APPROVED_ON { get; set; }

        public string? APPROVED_RESULT { get; set; }

        public string? REJECTED_RESULT { get; set; }

        public string REJECTED_BY { get; set; }

        public DateTime? REJECTED_ON { get; set; }
        public int? TOTAL_QTY_BILLTAX { get; set; }
        public string? CUSTID { get; set; }
        public int? TOTAL_BILL { get; set; }
        public int? TOTAL_QTY { get; set; }
        public string BOOK_NO { get; set; }
        public decimal? TOTAL_AMOUNT { get; set; }

        public int? TOTAL_BILLTAX { get; set; }
        public decimal? SUM_AMT_BILLTAX { get; set; }
        public decimal? SUM_EXCAMT_BILLTAX { get; set; }
        public string? FAIR_STATEMENT_CODE { get; set; }
        public string? FAIR_HEAD_TYPE { get; set; }
        public string FLAG_DEL { get; set; }

        public int? FAIR_ID { get; set; }
        public int? STEP_ID { get; set; }
        [ForeignKey("STEP_ID")]
        public MasStep MasStep { get; set; }

        [ForeignKey("FAIR_ID")] 
        public virtual FairData FairData { get; set; }
    }
}
