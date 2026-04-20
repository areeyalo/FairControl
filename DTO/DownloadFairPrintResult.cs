using FairControlManagement.Services;
namespace FairControlManagement.DTO
{
    public class DownloadFairPrintResult
    {
        public bool IsSuccess { get; set; }
        public bool IsTableError { get; set; }
        public bool IsMessageError { get; set; }
        public string ErrorMessage { get; set; }
        public string ErrorTableHtml { get; set; }
        public string FairStatementCode { get; set; }
        public string ErrorType { get; set; }
        public List<dynamic> UpdatedOrderDetails { get; set; } = new();
        public List<GeneratedFile> GeneratedFilePathsTemp { get; set; } = new();
        public List<GeneratedFile> GeneratedFilePathsTax { get; set; } = new();

        public List<GeneratedFile> SummaryFilePaths { get; set; } = new();
        public List<int> FairsIds { get; set; } = new();

        public static DownloadFairPrintResult Success() => new() { IsSuccess = true };
        public static DownloadFairPrintResult Error(string msg) => new() { IsMessageError = true, ErrorMessage = msg };
        public static DownloadFairPrintResult ErrorWithTable(string html, string fairCode) => new() { IsTableError = true, ErrorTableHtml = html, FairStatementCode = fairCode };
    }

}
