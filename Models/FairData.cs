
#nullable disable
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FairControlManagement.Models;

[Table("FAIR")]
public class FairData
{
    public int FAIR_ID { get; set; }

    public string FAIR_DESC { get; set; }

    public DateTime FAIR_START_DATE { get; set; }

    public DateTime FAIR_END_DATE { get; set; }

    public string? FAIR_STATEMENT_CODE { get; set; }

    public string? CUSTID { get; set; }
    public string? FAIR_HEAD_TYPE { get; set; }

    public string? FAIR_STATUS { get; set; }

    [ForeignKey("FAIR_HEAD_TYPE")]
    public Company company { get; set; }

}


