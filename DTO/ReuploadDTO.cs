using faircontrolmanagement.Models;
using FairControlManagement.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FairControlManagement.DTO
{
    public class ReuploadDTO
    {
        public int? FairId { get; set; }
        public int? FairIdSearch { get; set; }

        public List<string>? BookIdList { get; set; }
        public List<SelectListItem>? ReserveBookList { get; set; }
        public List<SelectListItem>? FairNameList { get; set; }

        public List<SelectListItem>? FairNameListSearch { get; set; }
        public string? Message { get; set; } = string.Empty;

        public List<ReportBookHeader>? ReportBookHeader { get; set; }

        public List<ReportProductHeader>? ReportProductHeader { get; set; }

        public List<ReportBookDetail>? ReportBookDetail { get; set; }
    }
}
