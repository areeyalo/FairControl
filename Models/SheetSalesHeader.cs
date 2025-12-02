#nullable disable
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FairControlManagement.Models
{
    [Table("SHEET_SALES_HEADER")]
    public class SheetSalesHeader
    {
        [Key]
        public string HEAD_ID { get; set; }
        public int FAIR_ID { get; set; }

    }
}
