using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace faircontrolmanagement.DTO
{
    public class ResponseData
    {
        public string? Status { get; set; }
        public string? Message { get; set; }

        public int? StatusCode { get; set; }

        public dynamic? BookDetail { get; set; }

        public dynamic? ProductDetail { get; set; }

        public dynamic? CashierDetail { get; set; }
    }
}