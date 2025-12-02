using Microsoft.AspNetCore.Mvc.Rendering;

namespace FairControlManagement.DTO
{
    public class ImportSaveResult
    {
        public string WarningMessage { get; set; }
        public bool ShowUploadButton { get; set; }
        public bool ShowWarningModal { get; set; }
        public List<SelectListItem> FairList { get; set; }
        public UploadFairData ResponseData { get; set; }

        public bool HasMisMatch { get; set; }
        public string TempWarningMessage { get; set; }
        public bool TempShowUploadButton { get; set; }

    }
}
