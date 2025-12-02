
#nullable disable
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FairControlManagement.Models;


[Table("MASTER_FAIR_HEAD")]
public class Company
{
    [Key]
    public string? FAIR_HEAD_ID { get; set; }
    public string? FAIR_HEAD_TYPE { get; set; }
}