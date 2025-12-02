#nullable disable
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FairControlManagement.Models
{

    [Table("FCM_LOGS")]
    public class Logs
    {
        [Key]
        public int LOG_ID { get; set; }
        public string? LOG_ACTION { get; set; }
        public string? LOG_DETAIL { get; set; }
        public DateTime? CREATED_ON { get; set; }
        public string? CREATED_BY { get; set; }


    }
}
