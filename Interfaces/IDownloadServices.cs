using FairControlManagement.DTO;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FairControlManagement.Interfaces
{
    public interface IDownloadServices
    {
        List<SelectListItem> GetFairList(DateTime startDate, DateTime endDate);
        List<SelectListItem> SearchFairList(DateTime? startDate, DateTime? endDate);

        (int downloadCount, List<DownloadLog> logs)
        ProcessDownloadLogs(int fairId, DateTime? billDate);

        //Task<bool> ProcessDownloadAsync(string[] selectedFairId, string empId,
        //                           string sapHost, string sapUsername, string sapPassword);
        byte[] ExportErrorTableToExcel(string htmlTable, string fairCode);
    }
}
