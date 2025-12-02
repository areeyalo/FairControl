using FairControlManagement.DTO;
using FairControlManagement.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore.Storage;

namespace FairControlManagement.Interfaces
{
    public interface IImportRepository
    {
        List<SelectListItem> GetFairList(DateTime startDate, DateTime endDate);
        List<SelectListItem> SearchFairList(DateTime? startDate, DateTime? endDate);
        string GetFairHeadType(int fairId);

        int GetTotalBookNo();
        int GetTotalFiles();
        int GetTotalSuccess();
        int GetTotalError();

        List<ImportTempTotalFile> GetTempTotal();
        List<ImportTempOrderFile> GetTempOrder();
        List<ImportTempTaxFile> GetTempTax();
        List<UsersName> GetEmployees();
        List<ImportFile> GetImportFiles();
        void UpdateImportFile(ImportFile file);
        void SaveChanges();

        IDbContextTransaction BeginTransaction();
        List<FairData> GetFairListDate(DateTime startDate, DateTime endDate);
        void DeleteTempFiles(string bookNo);
        void DeleteTempTotalFiles(string bookNo);
        void DeleteTempOrderFiles(string bookNo);
        void DeleteTempTaxFiles(string bookNo);

       
    }

}
