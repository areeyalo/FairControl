using System.ComponentModel.DataAnnotations.Schema;

namespace FairControlManagement.Models
{
    [Table("FAIR_COM")]
    public class FairCom
    {
        public int FAIR_ID { get; set; }

        public int POINT_ID { get; set; }

        public string COM_ID { get; set; }

        public string COM_STATUS { get; set; }

        public DateTime? CREATED_ON { get; set; }

        public string CREATED_BY { get; set; }
       



    }
}
