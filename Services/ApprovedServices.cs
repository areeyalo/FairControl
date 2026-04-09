using System;
using System.Collections.Generic;
using System.Globalization;
using FairControlManagement.Controllers;
using FairControlManagement.DTO;
using FairControlManagement.Interfaces;
using FairControlManagement.Models;
using FairControlManagement.Repositories;
using Microsoft.AspNetCore.Mvc.Rendering;
using NuGet.Protocol.Core.Types;

namespace FairControlManagement.Services
{
    public class ApprovedServices : IApprovedServices
    {
        private readonly IApprovedRepository _approvedRepository;
        private readonly LogServices _logService;
        private readonly ILogger<ApprovedServices> _logger;
        private readonly IMasterDataServices _masterDataServices;

        public ApprovedServices(IApprovedRepository approvedRepository, LogServices logService, ILogger<ApprovedServices> logger, IMasterDataServices masterDataServices)
        {
            _approvedRepository = approvedRepository;
            _logService = logService;
            _logger = logger;
            _masterDataServices = masterDataServices;
        }

        public Task<List<SelectListItem>> GetFairsAsync()
        {
           
            DateTime start = DateTime.Now.AddMonths(-1);
            DateTime end = DateTime.Now;

            return _approvedRepository.GetFairsAsync(start, end);
        }


        public Task<List<SelectListItem>> SearchFairsAsync(DateTime? startDate, DateTime? endDate, string fairDesc)
        {
            return _approvedRepository.SearchFairsAsync(startDate, endDate, fairDesc);
        }

        public async Task<(List<FairDataDTO> FairData,List<SelectListItem> SelectFairItems,decimal TotalBill,decimal TotalQty,decimal TotalAmount,decimal TotalBillTax)> GetFairDataAsync(int fairId, string startDate, string endDate, string fairDesc)

        {
            DateTime? start = null;
            DateTime? end = null;

    
            if (string.IsNullOrWhiteSpace(startDate) && string.IsNullOrWhiteSpace(endDate))
            {
                start = DateTime.Now.AddMonths(-1);
                end = DateTime.Now;
            }
            else
            {
                if (DateTime.TryParseExact(startDate, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var startParsed))
                    start = startParsed;

                if (DateTime.TryParseExact(endDate, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var endParsed))
                    end = endParsed;
            }

            var fairDataQuery = await _approvedRepository.SearchFairsAsync(start, end, fairDesc);


            var uploadsFiles = await _approvedRepository.GetUploadsFileAsync(fairId);

            var groupedData = uploadsFiles
                .Where(f => f.FLAG_DEL == "0" && f.FAIR_ID == fairId && f.STEP_ID == 10)
                .GroupBy(f => f.BOOK_NO)
                .Select(g => new
                {
                    TotalBill = g.FirstOrDefault().TOTAL_BILL ?? 0,
                    TotalQty = g.FirstOrDefault().TOTAL_QTY ?? 0,
                    TotalAmount = g.FirstOrDefault().TOTAL_AMOUNT ?? 0,
                    TotalBillTax = g.FirstOrDefault().TOTAL_BILLTAX ?? 0
                }).ToList();

            decimal summaryBill = groupedData.Sum(g => g.TotalBill);
            decimal summaryQty = groupedData.Sum(g => g.TotalQty);
            decimal summaryAmount = groupedData.Sum(g => g.TotalAmount);
            decimal summaryBillTax = groupedData.Sum(g => g.TotalBillTax);

            var fairInfo = await _approvedRepository.GetFairAsync(fairId);

            var employees = await _approvedRepository.GetActiveEmployeesAsync();

            var customersDict = _masterDataServices.GetCustomersDict();
            var statementDict = _masterDataServices.GetStatementDict();

            var orderItemSummary = await _approvedRepository.GetOrderItemSummaryAsync();

            var reportHeaders = await _approvedRepository.GetReportBookHeaderDictAsync();

            var filesTotalList = (await _approvedRepository.GetImportTotalFilesAsync());

            var fairDataTable = uploadsFiles
                .GroupBy(f => f.BOOK_NO)
                .SelectMany(group =>
                {
                    var bookId = group.Key;
                    var fileList = new List<FairDataDTO>();

                    orderItemSummary.TryGetValue(bookId, out var sumNewNetPriceExcVat);
                    var totalFile = group.FirstOrDefault(f => f.FILE_NAME.Contains("TOTAL") || f.FILE_NAME.Contains("STOT"));
                    var taxFile = group.FirstOrDefault(f => f.FILE_NAME.Contains("TAX") || f.FILE_NAME.Contains("STAX"));

                    var bookTotalList = filesTotalList.Where(t => t.BOOK_NO == bookId).ToList();
                    reportHeaders.TryGetValue((fairId, bookId), out var reportHeader);

                    var emp = employees.FirstOrDefault(e => e.EMP_ID == totalFile.CREATED_BY);
                    string createdByName = emp != null ? $"{totalFile.CREATED_BY} - {emp.EMP_NAME} {emp.EMP_SURNAME}" : totalFile.CREATED_BY;

                    var dto = new FairDataDTO
                    {
                        FILE_ID = totalFile.FILE_ID,
                        FAIR_ID = totalFile.FAIR_ID ?? 0,
                        FILE_NAME = totalFile.FILE_NAME ?? "-",
                        FAIR_STATEMENT_CODE =
                                    statementDict.ContainsKey((totalFile.FAIR_STATEMENT_CODE ?? "").Trim().ToLower())
                                        ? $"{(totalFile.FAIR_STATEMENT_CODE ?? "").Trim().ToLower()} - {statementDict[(totalFile.FAIR_STATEMENT_CODE ?? "").Trim().ToLower()]}"
                                        : totalFile.FAIR_STATEMENT_CODE ?? "-",
                        CUSTID =
                                    customersDict.ContainsKey(totalFile.CUSTID)
                                        ? $"{totalFile.CUSTID} - {customersDict[totalFile.CUSTID]}"
                                        : totalFile.CUSTID ?? "-",
                        BOOK_ID = bookId,
                        CREATED_BY = createdByName,
                        CREATED_ON = totalFile.CREATED_ON,
                        BILL_DATE = totalFile.BILL_DATE,
                        TOTAL_BILL = totalFile.TOTAL_BILL ?? 0,
                        BILL_NO_EXCVAT = bookTotalList.Where(o => string.IsNullOrEmpty(o.BILL_TAX_ID)).Count(),
                        QTY_EXCVAT = bookTotalList.Where(o => string.IsNullOrEmpty(o.BILL_TAX_ID)).Sum(o => o.TOTAL_QTY ?? 0),
                        TOTAL_AMT_EXCVAT = totalFile.TOTAL_AMT_EXCVAT ?? 0,
                        TOTAL_QTY = totalFile.TOTAL_QTY ?? 0,
                        TOTAL_AMOUNT = totalFile.TOTAL_AMOUNT ?? 0,
                        TOTAL_AMOUNT_BEFORE_VAT = sumNewNetPriceExcVat,
                        BILL_TAX_ID = (totalFile.TOTAL_BILLTAX ?? 0).ToString(),
                        TOTAL_QTY_BILLTAX = totalFile.TOTAL_QTY_BILLTAX ?? 0,
                        SUM_AMT_BILLTAX = totalFile.SUM_AMT_BILLTAX ?? 0,
                        SUM_EXCAMT_BILLTAX = taxFile?.SUM_EXCAMT_BILLTAX ?? 0,
                        FAIR_DESC = fairInfo != null ? fairInfo.FAIR_DESC : "-",
                        TOTAL_BILLNO_REPORT = (reportHeader != null) ? (reportHeader.BILL_END - (reportHeader.CANCEL_BILL_COUNT ?? 0)) : 0,
                        TOTAL_QTY_REPORT = reportHeader?.NET_QUANTITY ?? 0,
                        TOTAL_AMOUNT_REPORT = reportHeader?.NET_AMOUNT ?? 0,
                        TAX_TOTAL_BILL_REPORT = reportHeader?.TAX_TOTAL_BILL ?? 0,
                        TAX_TOTAL_QTY_REPORT = reportHeader?.TAX_TOTAL_QTY ?? 0,
                        TAX_TOTAL_AMOUNT_INCVAT_REPORT = reportHeader?.TAX_TOTAL_AMOUNT ?? 0,
                        TAX_TOTAL_AMOUNT_EXCVAT_REPORT = (reportHeader?.TAX_TOTAL_AMOUNT ?? 0m) - (reportHeader?.TAX_TOTAL_VAT ?? 0m)

                    };


                    dto.DIFF_BILL_TAX_ID = false;
                    dto.DIFF_TOTAL_QTY_BILLTAX = false;
                    dto.DIFF_SUM_AMT_BILLTAX = false;
                    dto.DIFF_SUM_AMT_EXCVAT_BILLTAX = false;
                    dto.DIFF_TOTAL_BILL = false;
                    dto.DIFF_TOTAL_QTY = false;
                    dto.DIFF_TOTAL_AMOUNT = false;


                    bool hasPdfData =
                        (dto.TAX_TOTAL_BILL_REPORT.HasValue && dto.TAX_TOTAL_BILL_REPORT.Value != 0) ||
                        (dto.TAX_TOTAL_QTY_REPORT.HasValue && dto.TAX_TOTAL_QTY_REPORT.Value != 0) ||
                        (dto.TAX_TOTAL_AMOUNT_INCVAT_REPORT.HasValue && dto.TAX_TOTAL_AMOUNT_INCVAT_REPORT.Value != 0) ||
                        (dto.TAX_TOTAL_AMOUNT_EXCVAT_REPORT.HasValue && dto.TAX_TOTAL_AMOUNT_EXCVAT_REPORT.Value != 0) ||
                        (dto.TOTAL_BILLNO_REPORT.HasValue && dto.TOTAL_BILLNO_REPORT.Value != 0) ||
                        (dto.TOTAL_QTY_REPORT.HasValue && dto.TOTAL_QTY_REPORT.Value != 0) ||
                        (dto.TOTAL_AMOUNT_REPORT.HasValue && dto.TOTAL_AMOUNT_REPORT.Value != 0);

                    if (hasPdfData)
                    {
                        dto.DIFF_BILL_TAX_ID = (dto.BILL_TAX_ID ?? "") != (dto.TAX_TOTAL_BILL_REPORT?.ToString() ?? "");
                        dto.DIFF_TOTAL_QTY_BILLTAX = (dto.TOTAL_QTY_BILLTAX ?? 0) != (dto.TAX_TOTAL_QTY_REPORT ?? 0);
                        dto.DIFF_SUM_AMT_BILLTAX = (dto.SUM_AMT_BILLTAX ?? 0) != (dto.TAX_TOTAL_AMOUNT_INCVAT_REPORT ?? 0);
                        dto.DIFF_SUM_AMT_EXCVAT_BILLTAX = (dto.SUM_EXCAMT_BILLTAX ?? 0) != (dto.TAX_TOTAL_AMOUNT_EXCVAT_REPORT ?? 0);
                        dto.DIFF_TOTAL_BILL = (dto.TOTAL_BILL ?? 0) != (dto.TOTAL_BILLNO_REPORT ?? 0);
                        dto.DIFF_TOTAL_QTY = (dto.TOTAL_QTY ?? 0) != (dto.TOTAL_QTY_REPORT ?? 0);
                        dto.DIFF_TOTAL_AMOUNT = (dto.TOTAL_AMOUNT ?? 0) != (dto.TOTAL_AMOUNT_REPORT ?? 0);
                    }


                    dto.IS_INCORRECT =
                        dto.DIFF_BILL_TAX_ID ||
                        dto.DIFF_TOTAL_QTY_BILLTAX ||
                        dto.DIFF_SUM_AMT_BILLTAX ||
                        dto.DIFF_SUM_AMT_EXCVAT_BILLTAX ||
                        dto.DIFF_TOTAL_BILL ||
                        dto.DIFF_TOTAL_QTY ||
                        dto.DIFF_TOTAL_AMOUNT;


                    fileList.Add(dto);
                    return fileList;
                })
               .OrderBy(x => x.BILL_DATE == null)
                    .ThenBy(x => x.BILL_DATE)
                    .ThenBy(x =>
                    {

                        return int.TryParse(x.BOOK_ID?.Trim(), out var n) ? n : int.MaxValue;
                }).ToList();

            return (fairDataTable,fairDataQuery,summaryBill,summaryQty,summaryAmount,summaryBillTax);

        }

        public async Task<bool> ApproveBooksAsync(string selectedBookIds, string approvedNote, string incorrectBookIds, string empId, string url, string ip)
        {
            try
            {
                if (string.IsNullOrEmpty(selectedBookIds))
                    return false;

                var bookIds = selectedBookIds.Split(',', StringSplitOptions.RemoveEmptyEntries);

                var incorrectIds = (incorrectBookIds ?? "")
                    .Split(',', StringSplitOptions.RemoveEmptyEntries);

                await _approvedRepository.ApproveBooksAsync(bookIds, incorrectIds, approvedNote, empId);

                await _logService.SaveLog("APPROVED", $"APPROVED BOOKNO: {selectedBookIds}", "อนุมัติข้อมูลสำเร็จ", empId, url, ip);

                return true;
            }
            catch
            {
                return false;
            }
        }


        public async Task<bool> RejectBooksAsync(string selectedBookIds, string rejectNote, string empId, string url, string ip)
        {
            try
            {
                if (string.IsNullOrEmpty(selectedBookIds)) return false;

                var bookIds = selectedBookIds.Split(',');
                await _approvedRepository.RejectBooksAsync(bookIds, rejectNote, empId);
                await _logService.SaveLog("REJECTED", $"REJECTED BOOKNO: {selectedBookIds}", "ปฏิเสธข้อมูลสำเร็จ", empId, url, ip);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<UploadFairData> GetFileDetailAsync(int fileId, string fileType)
        {
            try
            {
                return await _approvedRepository.GetFileDetailAsync(fileId, fileType);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting file detail for fileId {fileId}");
                return null;
            }
        }

    }

}
