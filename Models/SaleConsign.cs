using Microsoft.VisualBasic;

namespace FairControlManagement.Models
{
    public class SaleConsign
    {
        public string SALES_NO { get; set; }

        public string SALES_DATE { get; set; }
        public string SOLD_TO { get; set; }

        public string SALES_ORG { get; set; }

        public string DISTR_CHAN { get; set; }

        public string DIVISION { get; set; }

        public DateTime? FAIR_START_DATE { get; set; }
    }
}
