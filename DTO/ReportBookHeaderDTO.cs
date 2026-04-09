namespace FairControlManagement.DTO
{
    public class ReportBookHeaderDTO
    {
        public string BOOK_ID { get; set; }
        public decimal SALE_QUANTITY { get; set; }
        public decimal SALE_AMOUNT { get; set; }
        public int? TAX_TOTAL_BILL { get; set; }
        public decimal TAX_TOTAL_QTY { get; set; }
        public decimal? TAX_TOTAL_AMOUNT { get; set; }
        public int? BILL_END { get; set; }
        public int? CANCEL_BILL_COUNT { get; set; }
        public decimal? TAX_TOTAL_VAT { get; set;}
        public decimal? NET_QUANTITY { get; set; }
        public decimal? NET_AMOUNT { get; set; }

        public int FAIR_ID { get; set; }
    }
}
