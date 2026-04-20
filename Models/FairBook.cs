
#nullable disable
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FairControlManagement.Models;

[Table("FAIR_BOOK")]
public class FairBook
{
    public int BOOK_ID { get; set; }

    public int YEAR { get; set; }

    public int FAIR_COM_ID { get; set; }

}


