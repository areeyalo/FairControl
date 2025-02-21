namespace FairControlManagement.DTO
{
    public class FairDataDTO
    {

        public int FILE_ID { get; set; }
        public int FAIR_ID { get; set; }
        public string FILE_NAME { get; set; }
        public string FILE_STATUS { get; set; }
        public DateTime? CREATED_ON { get; set; }
        public string CREATED_BY { get; set; }
        public string FILE_PATH { get; set; }
        public string FAIR_DESC { get; set; } // คำอธิบายจากแฟร์
        public string BOOK_ID { get; set; } // เพิ่มฟิลด์ใหม่แบบชั่วคราว

    }
}
