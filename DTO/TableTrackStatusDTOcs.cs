namespace FairControlManagement.DTO
{
    public class TableTrackStatusDTO
    {
       
        public int FILE_ID { get; set; }
        public int? FAIR_ID { get; set; }
        public string? FILE_NAME { get; set; }
        public string? CUSTID { get; set; }
        public string? CREATED_BY { get; set; }
        public DateTime? CREATED_ON { get; set; }
        public string? APPROVED_BY { get; set; }
        public string? REJECTED_BY { get; set; }
        public DateTime? BILL_DATE { get; set; }
        public string? FAIR_DESC { get; set; }
        public string? CREATED_NAME { get; set; }
        public string? CREATED_SURNAME { get; set; }
        public string? APPROVED_NAME { get; set; }
        public string? APPROVED_SURNAME { get; set; }
        public string? REJECTED_NAME { get; set; }
        public string? REJECTED_SURNAME { get; set; }
        public string? BOOK_NO { get; set; } 
        public int? STEP_ID { get; set; }
        public DateTime? APPROVED_ON { get; set; }
        public DateTime? REJECTED_ON { get; set; }
        public string? FAIR_STATEMENT_CODE { get; set; }
        public string? REJECTED_RESULT { get; set; }
        public string? FIRST_BILL { get; set; }
        public string? LAST_BILL { get; set; }
    }
}
