#nullable disable
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FairControlManagement.Models
{

    [Table("MASTER_USER_ROLE")]
    public class UserRoles
    {
        [Key]
        public int ID { get; set; }
        public string? EMP_ID { get; set; }
        public string? ROLE { get; set; }
        public bool? FLAG_DEL { get; set; }

    }
}
