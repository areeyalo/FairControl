namespace FairControlManagement.DTO
{
    public class FairBookDTO
    {
        public int? FAIR_ID { get; set; }
        public string? COM_ID { get; set; }
        public string? COM_STATUS { get; set; }
        public int? BOOK_ID { get; set; }
        public int? YEAR { get; set; }

        public string? COM_TYPE_CODE { get; set; }
        public DateTime? ACTIVEDATE { get; set; }

        public int? COM_TYPE_ID { get; set; }
    }
}
