using System;
using System.Collections.Generic;
using FairControlManagement.DTO;
using FairControlManagement.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FairControlManagement.Repositories
{
    public interface ITrackStatusRepository
    {
        List<FairDataDTO> GetFairData(DateTime startDate, DateTime endDate);
        
        List<SelectListItem> GetFairs(DateTime? startDate = null, DateTime? endDate = null, string fairDesc = "");
        List<SelectListItem> GetFairsByBillDate(DateTime? billStart = null, DateTime? billEnd = null, string fairDesc = "");
        int GetTotalBookIndex(DateTime startDate, DateTime endDate);
        int GetTotalBookImportIndex(DateTime startDate, DateTime endDate);
        int GetTotalBookApprovedIndex(DateTime startDate, DateTime endDate);

        int CountTotalBook(List<(string BookNo, int StepId)> uploadBooks);
        int CountTotalBookImport(List<(string BookNo, int StepId)> uploadBooks);
        int CountTotalBookApproved(List<(string BookNo, int StepId)> uploadBooks);
        UploadFairData SelectFairData(int? fairId, string startDate, string endDate,string billStart, string billEnd, string fairDesc,bool selectedBillDate, bool selectedFairDate);

        List<ImportTotalFile> GetImportTotalFiles(int fileId);
        List<ImportOrderFile> GetImportOrderFiles(int fileId);
        List<ImportTaxFile> GetImportTaxFiles(int fileId);
    }
}
