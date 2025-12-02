namespace FairControlManagement.DTO
{
    public class BookSummaryDTO
    {
        public string BookNo { get; set; }
        public int FairId { get; set; }
        public string FairDesc { get; set; }


        public decimal? TotalAmount { get; set; }
        public decimal? TotalVat { get; set; }
        public decimal? TotalNetExcVat { get; set; }
        public decimal? TotalNetIncVat { get; set; }


        public int? SumQty { get; set; }
        public decimal? OrderVat { get; set; }
        public decimal? OrderNetExcVat { get; set; }
        public decimal? OrderNetIncVat { get; set; }


        public string TaxInvoiceNo { get; set; }
        public DateTime? TaxInvoiceDate { get; set; }
        public decimal? TaxAmount { get; set; }


        public bool IsFromTemp { get; set; }

    }
}
