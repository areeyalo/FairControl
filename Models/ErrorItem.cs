namespace FairControlManagement.Models
{
    public class ErrorItem
    {
        public string BookNo { get; set; }
        public string BillNo { get; set; }
        public string Item { get; set; }
        public string SaleNo { get; set; } 
        public string Plant { get; set; }  
        public string StgeLoc { get; set; } 
        public float MissingQty { get; set; }
        public bool NoSaleOrder { get; set; } = false; 
    }
}
