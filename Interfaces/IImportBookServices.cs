using FairControlManagement.DTO;

namespace FairControlManagement.Interfaces
{
    public interface IImportBookServices
    {
        Task<ImportFairResult> ValidateUploadFilesAsync(UploadFairData data,string empId,string url,string ip);

    }

}