using Microsoft.AspNetCore.Mvc.Rendering;

namespace FairControlManagement.DTO
{
    
        public class ImportFairResult
        {
            public UploadFairData UploadFairData { get; set; } = new();
            public List<SelectListItem> SelectFairItems { get; set; } = new();
            public bool HasWarning { get; set; } = false;
            public string WarningMessage { get; set; } = string.Empty;
            public bool ShowUploadButton { get; set; } = true;
        }

    
}
