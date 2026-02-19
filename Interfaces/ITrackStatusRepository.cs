using System;
using System.Collections.Generic;
using FairControlManagement.DTO;
using FairControlManagement.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FairControlManagement.Repositories
{
    public interface ITrackStatusRepository
    {
        Dictionary<int, SummaryResultDTO> GetSummaryByFairDate(DateTime startDate, DateTime endDate);

        List<TableTrackStatusDTO> GetUploadsByFairDate(DateTime startDate, DateTime endDate);

        List<SelectListItem> GetFairs(DateTime? startDate = null, DateTime? endDate = null, string fairDesc = "");
        List<SelectListItem> GetFairsByBillDate(DateTime? billStart = null, DateTime? billEnd = null, string fairDesc = "");
        int GetTotalBookIndex(DateTime startDate, DateTime endDate);
        int GetTotalBookImportIndex(DateTime startDate, DateTime endDate);
        int GetTotalBookApprovedIndex(DateTime startDate, DateTime endDate);

        int CountTotalBook(List<(string BookNo, int StepId)> uploadBooks);
        int CountTotalBookImport(List<(string BookNo, int StepId)> uploadBooks);
        int CountTotalBookApproved(List<(string BookNo, int StepId)> uploadBooks);
        Dictionary<int, SummaryResultDTO> GetOrderItemSummary(List<int> fairIds);
        List<TableTrackStatusDTO> GetUploads(List<int> fairIds);
        List<ImportTotalFile> GetImportTotalFiles(int fileId);
        List<ImportOrderFile> GetImportOrderFiles(int fileId);
        List<ImportTaxFile> GetImportTaxFiles(int fileId);

        Task<List<UploadsFile>> GetUploadsFilesByMultipleFairsAsync(List<int> fairIds, DateTime? startFair, DateTime? endFair,
         DateTime? startBill, DateTime? endBill, string fairDesc);

        Task<List<UsersName>> GetActiveEmployeesAsync();

        Task<Dictionary<int, decimal>> GetOrderItemSummaryAsync();

        Task<List<ImportTotalFile>> GetImportTotalFilesAsync();
    }
}
