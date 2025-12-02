#nullable disable
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FairControlManagement.Models
{

    [Table("MASTER_ROLES")]
    public class MasterRoles
    {
        [Key]
        public int ROLE_ID { get; set; }
        public string ROLE_NAME { get; set; }
        public bool? FLAG_DEL { get; set; }


    }
}
