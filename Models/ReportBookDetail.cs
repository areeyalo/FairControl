using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace faircontrolmanagement.Models
{
    [Table("FCM_REPORT_BOOK_DETAIL")]
    public class ReportBookDetail
    {
        [Key]
        [Column("REPORT_ID_OOD")]
        public int REPORT_ID_OOD { get; set; }

        [Column("REPORT_ID")]
        public int REPORT_ID { get; set; }

        [Column("BILL_NAME")]
        public string? BILL_NAME { get; set; }

        [Column("QTY")]
        public decimal? QTY { get; set; }

        [Column("AMOUNT")]
        public decimal? AMOUNT { get; set; }

        [Column("CREATED_ON")]
        public DateTime? CREATED_ON { get; set; }

        [Column("CREATED_BY")]
        public string? CREATED_BY { get; set; }

    }
}