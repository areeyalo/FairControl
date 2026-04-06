
#nullable disable
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FairControlManagement.Models;

[Table("FAIR_COM")]
public class FairCom
{
    public int FAIR_COM_ID { get; set; }

    public int FAIR_ID { get; set; }

}