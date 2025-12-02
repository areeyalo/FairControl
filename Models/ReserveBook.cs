using System.ComponentModel.DataAnnotations.Schema;
using System.Runtime.Serialization;

namespace FairControlManagement.Models
{
    [Table("TEMP_RESERVE_BOOK")]
    public class TempReserveBook
    {
        public int? FAIR_ID { get; set; }
        public int? POINT_ID { get; set; }
        public int RESERVE_BOOK { get; set; }
        public DateTime? CREATED_ON { get; set; }
        public string? CREATED_BY { get; set; }
        public DateTime? ACTIVATEDATE { get; set; }
    }
}
