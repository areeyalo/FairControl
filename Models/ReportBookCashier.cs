using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace faircontrolmanagement.Models
{
    [Table("FCM_REPORT_BOOK_CASHIER")]
    public class ReportBookCashier
    {
        [Key]
        [Column("CASHIER_ID")]
        public int CASHIER_ID { get; set; }


        [Column("REPORT_ID")]
        public int REPORT_ID { get; set; }

        [Column("CASHIER_NAME")]
        public string? CASHIER_NAME { get; set; }

        [Column("QTY", TypeName = "decimal(18,0)")]
        public decimal? QTY { get; set; }

        [Column("AMOUNT", TypeName = "decimal(18,2)")]
        public decimal? AMOUNT { get; set; }

        [Column("BILL_START")]
        public int BILL_START { get; set; }

        [Column("BILL_END")]
        public int BILL_END { get; set; }
    }
}