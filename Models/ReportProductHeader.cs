using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace faircontrolmanagement.Models
{
    [Table("FCM_REPORT_PRODUCT_HEADER")]
    public class ReportProductHeader
    {

        [Key]
        [Column("DATA_ID")]
        public int DATA_ID { get; set; }

        [Column("FAIR_ID")]
        public int FAIR_ID { get; set; }

        [Column("BOOK_ID")]
        public string? BOOK_ID { get; set; }

        [Column("DATA_DATE")]
        public DateTime DATA_DATE { get; set; }

        [Column("TOTAL_AMOUNT")]
        public decimal TOTAL_AMOUNT { get; set; }

        [Column("TOTAL_QTY")]
        public int TOTAL_QTY { get; set; }

        [Column("CREATED_BY")]
        public string? CREATED_BY { get; set; }

        [Column("CREATED_ON")]
        public DateTime CREATED_ON { get; set; }

        [Column("PATH_FILE")]
        public string? PATH_FILE { get; set; }

        [Column("UPDATED_ON")]
        public DateTime? UPDATED_ON { get; set; }

        [Column("UPDATED_BY")]
        public string? UPDATED_BY { get; set; }

        [Column("FLAG_DEL")]
        public bool? FLAG_DEL { get; set; }
    }
}