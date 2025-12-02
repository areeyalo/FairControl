using FairControlManagement.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore.Storage;

namespace FairControlManagement.Interfaces
{
    public interface IImportSaveRepository
    {
        // SELECT TEMP
        List<ImportFile> GetTempFiles();
        List<ImportTempTotalFile> GetTempTotalFiles();
        List<ImportTempOrderFile> GetTempOrderFiles();
        List<ImportTempTaxFile> GetTempTaxFiles();

        // INSERT MAIN
        void InsertUploadsFile();
        void InsertTotalFiles();
        void InsertOrderFiles();
        void InsertTaxFiles();

        // DELETE TEMP
        void DeleteTempFiles();
        void DeleteTempTotalFiles();
        void DeleteTempOrderFiles();
        void DeleteTempTaxFiles();

        int CountUploadsFile();
        int CountTotalFile();
        int CountOrderFile();
        int CountTaxFile();

        // ORDER ITEM

        List<ImportTempOrderItem> SplitQtyAndCalculateVAT(List<ImportTempOrderFile> tempOrderFiles, out string vatErrorMessage);
        void InsertOrderItems(List<ImportTempOrderItem> items);
        void DeleteTempOrderItems(List<ImportTempOrderItem> items);

        // FAIR LIST
        List<SelectListItem> GetFairListForSave(DateTime startDate, DateTime endDate);

        IDbContextTransaction BeginTransaction();
    }
}
