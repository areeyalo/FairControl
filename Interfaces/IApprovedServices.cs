using FairControlManagement.DTO;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FairControlManagement.Interfaces
{
    public interface IApprovedServices
    {
        Task<List<SelectListItem>> GetFairsAsync();
        Task<List<SelectListItem>> SearchFairsAsync(DateTime? startDate, DateTime? endDate, string fairDesc);
        Task<(List<FairDataDTO> FairData, List<SelectListItem> SelectFairItems, decimal TotalBill, decimal TotalQty, decimal TotalAmount, decimal TotalBillTax)> GetFairDataAsync(int fairId, string startDate, string endDate, string fairDesc);

        Task<bool> ApproveBooksAsync(string selectedBookIds,string approvedNote,string incorrectBookIds,string empId,string url,string ip);
        Task<bool> RejectBooksAsync(string selectedBookIds, string rejectNote, string empId, string url, string ip);

        Task<UploadFairData> GetFileDetailAsync(int fileId, string fileType);
    }
}
