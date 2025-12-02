using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace faircontrolmanagement.Models
{
    [Table("FCM_REPORT_PRODUCT_DETAIL")]
    public class ReportProductDetail
    {
        [Key]
        [Column("DETAIL_ID")]
        public int DETAIL_ID { get; set; }

        [Column("DATA_ID")]
        public int? DATA_ID { get; set; }

        [Column("PRODUCT_NAME")]
        public string? PRODUCT_NAME { get; set; }

        [Column("QTY")]
        public int? QTY { get; set; }

        [Column("AMOUNT")]
        public decimal? AMOUNT { get; set; }

    }
}