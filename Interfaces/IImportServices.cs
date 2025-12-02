using FairControlManagement.DTO;
using FairControlManagement.Models;

namespace FairControlManagement.Interfaces
{
    public interface IImportServices
    {
        UploadFairData LoadIndexPage(List<int> roleIds);
        UploadFairData SearchFair(DateTime? startDate, DateTime? endDate, string fairDesc);
        string GetFairHeadType(int fairId);
        object GetFileStatus();
        List<FairDataDTO> GenerateFairData();
        UploadFairData GetFileDetail(int fileId);
        Task<bool> DeleteBookAsync(string bookNo, string empId, string url, string ip);

        List<FairDataDTO> GetFairListDate(DateTime startDate, DateTime endDate);

    }
}
