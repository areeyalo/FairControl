namespace FairControlManagement.DTO
{
    public class SummaryResultDTO
    {
        public int FILE_ID { get; set; }
        public int SUM_QTY { get; set; }
        public decimal SUM_NETPRICE_INCVAT { get; set; }
        public decimal SUM_NEW_VAT_AMT { get; set; }
        public decimal SUM_NEW_NET_PRICE_EXCVAT { get; set; }
        public int TOTAL_BILL { get; set; }


    }
}
