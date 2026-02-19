using System;
using System.Collections.Generic;
using FairControlManagement.DTO;
using FairControlManagement.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FairControlManagement.Services
{
    public interface ITrackStatusServices
    {
        List<FairDataDTO> GetFairData(DateTime startDate, DateTime endDate, out int totalSUM_QTY, out decimal totalSUM_NEW_VAT_AMT,
             out decimal totalSUM_NEW_NET_PRICE_EXCVAT, out decimal totalSUM_NETPRICE_INCVAT, out int totalNEW_TOTAL_BILL);
        List<SelectListItem> GetFairs(DateTime? startDate = null, DateTime? endDate = null, string fairDesc = "");
        List<SelectListItem> GetFairsByBillDate(DateTime? billStart = null, DateTime? billEnd = null, string fairDesc = "");

        int GetTotalBookIndex(DateTime startDate, DateTime endDate);
        int GetTotalBookImportIndex(DateTime startDate, DateTime endDate);
        int GetTotalBookApprovedIndex(DateTime startDate, DateTime endDate);

        int CountTotalBook(List<(string BookNo, int StepId)> uploadBooks);
        int CountTotalBookImport(List<(string BookNo, int StepId)> uploadBooks);
        int CountTotalBookApproved(List<(string BookNo, int StepId)> uploadBooks);
        UploadFairData SelectFairData(List<int> fairIds, string startDate, string endDate,
            string billStart, string billEnd, string fairDesc,
            bool selectedBillDate, bool selectedFairDate,out int totalSUM_QTY, out decimal totalSUM_NEW_VAT_AMT,
             out decimal totalSUM_NEW_NET_PRICE_EXCVAT, out decimal totalSUM_NETPRICE_INCVAT, out int totalNEW_TOTAL_BILL);
        UploadFairData FilterFairDataByStatus(UploadFairData data, int? status, List<int> fairIds);
        DateTime? ParseDate(string date);

        UploadFairData GetFileDetail(int fileId, string fileType);

        byte[] ExportSummaryDataToExcel(List<FairDataDTO> data, int totalSUM_QTY, decimal totalSUM_NEW_VAT_AMT,
             decimal totalSUM_NEW_NET_PRICE_EXCVAT, decimal totalSUM_NETPRICE_INCVAT, int totalNEW_TOTAL_BILL);

        byte[] ExportDetailDataToExcel(List<FairDataDTO> data);

        Task<List<FairDataDTO>> GetExportDataAsync(List<int> fairIds, string startDate, string endDate, string billStart, string billEnd, string fairDesc, bool selectedBillDate, bool selectedFairDate);

    }

}
