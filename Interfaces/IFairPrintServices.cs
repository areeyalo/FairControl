using FairControlManagement.DTO;

namespace FairControlManagement.Interfaces
{
    public interface IFairPrintServices
    {
        Task<DownloadFairPrintResult> DownloadAndSaveAsync(string[] selectedFairIds, string empId, string ip, string url);

        public string GenerateDownloadLogJson(List<dynamic> updatedOrderDetails);

        Task LogDownloadAsync(List<dynamic> updatedOrderDetails, List<int> fairsIds, string empId, string url, string ip);
    }
}
