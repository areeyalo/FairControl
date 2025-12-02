using FairControlManagement.DTO;

namespace FairControlManagement.Interfaces
{
    public interface IImportSaveServices
    {
        Task<ImportSaveResult> SaveImportData(string empId, string url, string ip);

    }
}
