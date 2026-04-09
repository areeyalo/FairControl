using FairControlManagement.DTO;
using FairControlManagement.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FairControlManagement.Interfaces
{
    public interface IApprovedRepository
    {

        Task<List<SelectListItem>> GetFairsAsync(DateTime startDate, DateTime endDate);
        Task<List<SelectListItem>> SearchFairsAsync(DateTime? startDate, DateTime? endDate, string fairDesc);
        Task<List<UploadsFile>> GetUploadsFileAsync(int fairId, int stepId = 10);
        Task<FairData?> GetFairAsync(int fairId);
        Task<List<UsersName>> GetActiveEmployeesAsync();
        Task<List<ImportTotalFile>> GetImportTotalFilesAsync();
        Task<Dictionary<(int FairId, string BookId), ReportBookHeaderDTO>> GetReportBookHeaderDictAsync();
        Task<Dictionary<string, decimal>> GetOrderItemSummaryAsync();

        Task ApproveBooksAsync(IEnumerable<string> bookIds, IEnumerable<string> incorrectBookIds, string approvedNote, string empId);
        Task RejectBooksAsync(IEnumerable<string> bookIds, string rejectNote, string empId);

        Task<UploadFairData> GetFileDetailAsync(int fileId, string fileType);

    }
}
