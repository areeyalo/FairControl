#nullable disable
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FairControlManagement.Models
{

    [Table("FCM_MASTER_PAGE")]
    public class MasterPage
    {
        [Key]
        public int PAGE_ID { get; set; }
        public string? PAGE_NAME { get; set; }
        public bool? FLAG_DEL { get; set; }
        public int? ROLE_ID { get; set; }

        [ForeignKey("ROLE_ID")]
        public MasterRoles MasterRoles { get; set; }

    }
}
