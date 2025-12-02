namespace FairControlManagement.DTO
{
    public class DownloadDetail
    {
        public int FAIR_ID { get; set; }  
        public List<string> BOOKNO { get; set; } = new List<string>();
        public string BILL_DATE { get; set; } = "";
    }
}
