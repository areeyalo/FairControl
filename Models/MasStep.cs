#nullable disable
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FairControlManagement.Models
{
    [Table("FCM_MAS_STEP")]
    public class MasStep
    {
        [Key]
        public int? STEP_ID { get; set; }
        public string? STEP_NAME { get; set; }
    }
}
