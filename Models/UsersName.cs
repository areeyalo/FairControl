#nullable disable
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FairControlManagement.Models
{

    [Table("MASTER_USERNAME")]
    public class UsersName
    {
        [Key]
        public int ID { get; set; }
        public string? EMP_ID { get; set; }
        public string? EMP_NAME { get; set; }
        public string? EMP_SURNAME { get; set; }

        public string FLAG_DEL { get; set; }

    }

}
