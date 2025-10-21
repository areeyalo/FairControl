namespace FairControlManagement.Models
{
    public class OrderDetailDTO
    {
        public string BOOK_NO { get; set; }
        public string BILL_NO { get; set; }
        public int? LINE_ITEM { get; set; }
        public DateTime? BILL_DATE { get; set; }
        public string ITEM_SKU { get; set; }
        public decimal? QTY { get; set; }
        public decimal? NEW_NET_PRICE_EXCVAT { get; set; }
        public string BILL_TAX_ID { get; set; }
        public string CUSTID { get; set; }
        public string FAIR_STATEMENT_CODE { get; set; }
        public decimal? NET_PRICE_INCVAT { get; set; }
        
        public string SALES_NO { get; set; }
        public string PLANT { get; set; }
        public string STGE_LOC { get; set; }
    }
}
