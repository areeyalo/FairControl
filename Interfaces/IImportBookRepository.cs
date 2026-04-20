using FairControlManagement.DTO;
using FairControlManagement.Models;
using Microsoft.EntityFrameworkCore.Storage;

namespace FairControlManagement.Interfaces
{
    public interface IImportBookRepository
    {
        Task<List<FairDataDTO>> GetFairDataAsync();
        Task<List<FairData>> GetFairsAsync(DateTime startDate, DateTime endDate);
        Task<List<FairData>> GetFairsByIdAsync(int fairId);

        Task<string> GetFairHeadTypeAsync(int fairId);
        Task<string> GetCustomerIdAsync(int fairId);
        Task<string> GetFairStatementCodeAsync(int fairId);
        Task<string> GetUploaderByFileNameAsync(string fileName);
        Task<bool> IsFileExistingAsync(string fileName);
        Task AddImportFilesAsync(List<ImportFile> files);
        Task<List<ImportFile>> GetFilesToProcessAsync(int fairId);

        Task<Dictionary<string, int>> GetFileDictionaryAsync(List<ImportFile> importedFiles);

        Task<List<ImportTempTotalFile>> AddTempTotalFilesAsync(List<ImportTempTotalFile> files);

        Task<List<ImportTempOrderFile>> AddTempOrderFilesAsync(List<ImportTempOrderFile> files);

        Task<List<ImportTempTaxFile>> AddTempTaxFilesAsync(List<ImportTempTaxFile> files);

        Task<List<FairBookDTO>> GetValidBooksByFairIdAsync(int fairId);
    }

}
