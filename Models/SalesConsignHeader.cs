#nullable disable
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FairControlManagement.Models
{
    [Table("SALES_CONSIGN_HEADER")]
    public class SalesConsignHeader
    {
        [Key]
        public string SALES_CONSIGN_NO { get; set; }


    }
}
