#nullable disable
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FairControlManagement.Models
{

    [Table("MAS_FAIR")]
    public class MasFair
    {
        public string FAIR_CODE { get; set; }

        public string FAIR_NAME { get; set; }

        public string FLAG_STATUS { get; set; }
    }
}
