using System;
using System.Collections.Generic;
using FairControlManagement.DTO;
using FairControlManagement.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FairControlManagement.Services
{
    public interface ITrackStatusServices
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
        UploadFairData SelectFairData(int? fairId, string startDate, string endDate,
            string billStart, string billEnd, string fairDesc,
            bool selectedBillDate, bool selectedFairDate);
        UploadFairData FilterFairDataByStatus(UploadFairData data, int? status, int fairId);
        DateTime? ParseDate(string date);

        UploadFairData GetFileDetail(int fileId, string fileType);
    }

}
