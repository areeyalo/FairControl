using faircontrolmanagement.Models;
using FairControlManagement.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FairControlManagement.Interfaces
{
    public interface IReuploadService
    {
        Task<List<SelectListItem>> GetListReserveBookByFairId(int fairId);
        Task<List<SelectListItem>> GetFairNamebyLastNYear(int lastnYear, string fairStatus);

        Task<string> ReuploadReportData(int fairId, List<string> bookIdList, string updatedBy);
        Task<List<string>> GetDataListReserveBookByFairId(int fairId);

        Task<List<ReportBookHeader>> GetReportBookDatabyFairId(int fairId);
        Task<List<ReportProductHeader>> GetReportProductDatabyFairId(int fairId);
    }
}
