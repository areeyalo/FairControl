using FairControlManagement.Models;

namespace FairControlManagement.DTO
{
    public class DocumentDTO
    {
        public List<BookDataHeader>? BookDataHeaders { get; set; }

        public List<BookDataDetail>? BookDataDetails { get; set; }
        public string? BookId { get; set; }
        public string? DateStart { get; set; }
        public string? DateEnd { get; set; }

        public string? Message { get; set; } = string.Empty;
        public string? MessageSearch { get; set; } = string.Empty;
    }
}
