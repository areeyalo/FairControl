using DevFairPrintUpdate;

namespace FairControlManagement.DTO
{
    public class FairPrintResponse
    {
        public ZBAPI_FAIR_HEAD02[] OrderHeaders { get; set; }
        public ZBAPI_FAIR_ITEM02[] OrderItems { get; set; }
    }
}
