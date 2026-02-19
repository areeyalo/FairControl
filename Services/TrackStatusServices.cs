using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.Drawing.Diagrams;
using FairControlManagement.DTO;
using FairControlManagement.Interfaces;
using FairControlManagement.Models;
using FairControlManagement.Repositories;
using Humanizer;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace FairControlManagement.Services
{
    public class TrackStatusServices : ITrackStatusServices
    {
        private readonly ITrackStatusRepository _trackStatusRepository;
        private readonly IMasterDataServices _masterDataServices;
        private readonly IApprovedRepository _approvedRepository;
        private readonly ILogger<TrackStatusRepository> _logger;
        private readonly fairdatabaseContext _context;


        public TrackStatusServices(ITrackStatusRepository repository, IMasterDataServices masterDataServices, IApprovedRepository approvedRepository, ILogger<TrackStatusRepository> logger, fairdatabaseContext context)
        {
            _trackStatusRepository = repository;
            _masterDataServices = masterDataServices;
            _approvedRepository = approvedRepository;
            _logger = logger;
            _context = context;
        }

        public List<FairDataDTO> GetFairData(DateTime startDate, DateTime endDate, out int totalSUM_QTY,
            out decimal totalSUM_NEW_VAT_AMT, out decimal totalSUM_NEW_NET_PRICE_EXCVAT, out decimal totalSUM_NETPRICE_INCVAT, out int totalNEW_TOTAL_BILL)
        {
            totalSUM_QTY = 0;
            totalSUM_NEW_VAT_AMT = 0;
            totalSUM_NEW_NET_PRICE_EXCVAT = 0;
            totalSUM_NETPRICE_INCVAT = 0;
            totalNEW_TOTAL_BILL = 0;
            try
            {
                var customersDict = _masterDataServices.GetCustomersDict();
                var statementDict = _masterDataServices.GetStatementDict();
                var orderItemSummary = _trackStatusRepository.GetSummaryByFairDate(startDate, endDate);
                var uploadsRaw = _trackStatusRepository.GetUploadsByFairDate(startDate, endDate);

                var fairDataTable = uploadsRaw.Select(x =>
                {
                    orderItemSummary.TryGetValue(x.FILE_ID, out var sum);

                    string fairCode = (x.FAIR_STATEMENT_CODE ?? "").Trim().ToLower();
                    string fairStatementName = statementDict.ContainsKey(fairCode)
                        ? $"{fairCode} - {statementDict[fairCode]}"
                        : x.FAIR_STATEMENT_CODE ?? "-";

                    string custName = !string.IsNullOrEmpty(x.CUSTID) && customersDict.TryGetValue(x.CUSTID.Trim(), out var cName)
                        ? $"{x.CUSTID} - {cName}"
                        : x.CUSTID ?? "-";

                    string createdName = $"{x.CREATED_NAME} {x.CREATED_SURNAME}".Trim();
                    string approvedName = $"{x.APPROVED_NAME} {x.APPROVED_SURNAME}".Trim();
                    string rejectedName = $"{x.REJECTED_NAME} {x.REJECTED_SURNAME}".Trim();

                    return new FairDataDTO
                    {
                        FILE_ID = x.FILE_ID,
                        FAIR_ID = x.FAIR_ID ?? 0,
                        FILE_NAME = x.FILE_NAME ?? "-",
                        FAIR_STATEMENT_CODE = fairStatementName,
                        CUST_NAME = custName,
                        APPROVED_BY = $"{x.APPROVED_BY} - {approvedName}",
                        APPROVED_ON = x.APPROVED_ON,
                        BOOK_ID = x.BOOK_NO ?? "-",
                        BILL_START = x.FIRST_BILL ?? "-",
                        BILL_END = x.LAST_BILL ?? "-",
                        CREATED_BY = $"{x.CREATED_BY} - {createdName}",
                        CREATED_ON = x.CREATED_ON,
                        REJECTED_BY = $"{x.REJECTED_BY} - {rejectedName}",
                        REJECTED_ON = x.REJECTED_ON,
                        REJECTED_RESULT = x.REJECTED_RESULT ?? "-",
                        BILL_DATE = x.BILL_DATE,
                        STEP_ID = x.STEP_ID,
                        FAIR_DESC = x.FAIR_DESC ?? "-",
                        SUM_QTY = sum?.SUM_QTY ?? 0,
                        SUM_NETPRICE_INCVAT = sum?.SUM_NETPRICE_INCVAT ?? 0,
                        SUM_NEW_VAT_AMT = sum?.SUM_NEW_VAT_AMT ?? 0,
                        SUM_NEW_NET_PRICE_EXCVAT = sum?.SUM_NEW_NET_PRICE_EXCVAT ?? 0,
                        NEW_TOTAL_BILL = sum?.TOTAL_BILL ?? 0

                    };
                })
                    .OrderBy(x => x.BILL_DATE == null)
                    .ThenBy(x => x.BILL_DATE)
                    .ThenBy(x =>
                    {
                        return int.TryParse(x.BOOK_ID?.Trim(), out var n) ? n : int.MaxValue;
                    })
                    .ThenBy(x => x.FAIR_ID)
                    .ToList();

                totalSUM_QTY = fairDataTable.Sum(x => (int?)x.SUM_QTY) ?? 0;
                totalSUM_NEW_VAT_AMT = fairDataTable.Sum(x => (decimal?)x.SUM_NEW_VAT_AMT) ?? 0;
                totalSUM_NEW_NET_PRICE_EXCVAT = fairDataTable.Sum(x => (decimal?)x.SUM_NEW_NET_PRICE_EXCVAT) ?? 0;
                totalSUM_NETPRICE_INCVAT = fairDataTable.Sum(x => (decimal?)x.SUM_NETPRICE_INCVAT) ?? 0;
                totalNEW_TOTAL_BILL = fairDataTable.Sum(x => (int?)x.NEW_TOTAL_BILL) ?? 0;

                return fairDataTable;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetFairData");
                return new List<FairDataDTO>();
            }
        }


        public List<SelectListItem> GetFairs(DateTime? startDate = null, DateTime? endDate = null, string fairDesc = "") =>
            _trackStatusRepository.GetFairs(startDate, endDate, fairDesc);

        public List<SelectListItem> GetFairsByBillDate(DateTime? billStart = null, DateTime? billEnd = null, string fairDesc = "") =>
            _trackStatusRepository.GetFairsByBillDate(billStart, billEnd, fairDesc);


        public int GetTotalBookIndex(DateTime startDate, DateTime endDate) =>
            _trackStatusRepository.GetTotalBookIndex(startDate, endDate);

        public int GetTotalBookImportIndex(DateTime startDate, DateTime endDate) =>
            _trackStatusRepository.GetTotalBookImportIndex(startDate, endDate);

        public int GetTotalBookApprovedIndex(DateTime startDate, DateTime endDate) =>
            _trackStatusRepository.GetTotalBookApprovedIndex(startDate, endDate);
        public int CountTotalBook(List<(string BookNo, int StepId)> uploadBooks)
            => uploadBooks.Select(b => b.BookNo).Distinct().Count();

        public int CountTotalBookImport(List<(string BookNo, int StepId)> uploadBooks)
            => uploadBooks.Where(b => b.StepId == 10).Select(b => b.BookNo).Distinct().Count();

        public int CountTotalBookApproved(List<(string BookNo, int StepId)> uploadBooks)
            => uploadBooks.Where(b => b.StepId == 20).Select(b => b.BookNo).Distinct().Count();


        public UploadFairData SelectFairData(List<int> fairIds, string startDate, string endDate, string billStart, string billEnd, string fairDesc, bool selectedBillDate,
       bool selectedFairDate, out int totalSUM_QTY, out decimal totalSUM_NEW_VAT_AMT, out decimal totalSUM_NEW_NET_PRICE_EXCVAT, out decimal totalSUM_NETPRICE_INCVAT, out int totalNEW_TOTAL_BILL)
        {
            totalSUM_QTY = 0;
            totalSUM_NEW_VAT_AMT = 0;
            totalSUM_NEW_NET_PRICE_EXCVAT = 0;
            totalSUM_NETPRICE_INCVAT = 0;
            totalNEW_TOTAL_BILL = 0;

            try
            {

                var validIds = fairIds ?? new List<int>();
                string FairidList = validIds.Any() ? string.Join(",", validIds) : "0";

                //defaul วันที่ กรณีไม่ได้ search
                DateTime defaultStartDate = DateTime.Now.AddMonths(-1);
                DateTime defaultEndDate = DateTime.Now;

                DateTime? fairStart = ParseDate(startDate);
                DateTime? fairEnd = ParseDate(endDate);
                DateTime fairStartValue = fairStart ?? defaultStartDate;
                DateTime fairEndValue = fairEnd ?? defaultEndDate;

                DateTime? billStartDate = ParseDate(billStart);
                DateTime? billEndDate = ParseDate(billEnd);
                bool searchByBillDate = billStartDate.HasValue && billEndDate.HasValue;

                var orderItemSummary = _trackStatusRepository.GetOrderItemSummary(validIds);

                var uploadQuery = _context.UploadsFile.Where(u => u.FILE_STATUS != "E");
                if (validIds.Any())
                {
                    uploadQuery = uploadQuery.Where(u => validIds.Contains(u.FAIR_ID ?? 0));
                }

                var fairQuery = _context.FairData.AsQueryable();
                var fairQueryForDropdown = _context.FairData.Where(f => _context.UploadsFile.Any(u => u.FAIR_ID == f.FAIR_ID));

                //search billdate
                if (selectedBillDate && billStartDate.HasValue && billEndDate.HasValue)
                {
                    fairQueryForDropdown = fairQueryForDropdown.Where(f =>
                        _context.UploadsFile.Any(u =>
                            u.FAIR_ID == f.FAIR_ID &&
                            u.BILL_DATE >= billStartDate &&
                            u.BILL_DATE <= billEndDate
                        ));
                }
                //search fairdate
                else if (selectedFairDate && fairStart.HasValue && fairEnd.HasValue)
                {
                    fairQueryForDropdown = fairQueryForDropdown.Where(f =>
                        f.FAIR_START_DATE <= fairEndValue &&
                        f.FAIR_END_DATE >= fairStartValue
                    );
                }
                //ไม่ได้ search
                else
                {
                    fairQueryForDropdown = fairQueryForDropdown.Where(f =>
                        f.FAIR_START_DATE <= defaultEndDate &&
                        f.FAIR_END_DATE >= defaultStartDate
                    );
                }

                if (searchByBillDate)
                {
                    uploadQuery = uploadQuery
                        .Where(u => u.BILL_DATE >= billStartDate && u.BILL_DATE <= billEndDate);

                    fairQuery = fairQuery.Where(f => uploadQuery.Any(u => u.FAIR_ID == f.FAIR_ID));
                }
                else if (fairStart.HasValue || fairEnd.HasValue)
                {
                    fairQuery = fairQuery.Where(f =>
                        (!fairStart.HasValue || f.FAIR_END_DATE >= fairStart) &&
                        (!fairEnd.HasValue || f.FAIR_START_DATE <= fairEnd));

                    uploadQuery =
                        from u in uploadQuery
                        join f in fairQuery on u.FAIR_ID equals f.FAIR_ID
                        select u;
                }

                if (!string.IsNullOrEmpty(fairDesc))
                {
                    fairQuery = fairQuery.Where(f => f.FAIR_DESC.Contains(fairDesc));

                    uploadQuery =
                        from u in uploadQuery
                        join f in fairQuery on u.FAIR_ID equals f.FAIR_ID
                        select u;
                }

                var uploadsRaw = _trackStatusRepository.GetUploads(validIds);

                if (selectedBillDate && billStartDate.HasValue && billEndDate.HasValue)
                {

                    uploadsRaw = uploadsRaw.Where(u =>
                        u.BILL_DATE >= billStartDate.Value &&
                        u.BILL_DATE <= billEndDate.Value
                    ).ToList();
                }

                var customersDict = _masterDataServices.GetCustomersDict();
                var statementDict = _masterDataServices.GetStatementDict();

                var fairDataTable = uploadsRaw.Select(x =>
                {

                    orderItemSummary.TryGetValue(x.FILE_ID, out var sum);


                    string fairCode = (x.FAIR_STATEMENT_CODE ?? "").Trim().ToLower();
                    string fairStatementName = statementDict.ContainsKey(fairCode)
                        ? $"{fairCode} - {statementDict[fairCode]}"
                        : x.FAIR_STATEMENT_CODE ?? "-";

                    string custName = customersDict.ContainsKey(x.CUSTID)
                        ? $"{x.CUSTID} - {customersDict[x.CUSTID]}"
                        : x.CUSTID ?? "-";


                    string createdName = $"{x.CREATED_NAME} {x.CREATED_SURNAME}".Trim();
                    string approvedName = $"{x.APPROVED_NAME} {x.APPROVED_SURNAME}".Trim();
                    string rejectedName = $"{x.REJECTED_NAME} {x.REJECTED_SURNAME}".Trim();

                    return new FairDataDTO
                    {
                        FILE_ID = x.FILE_ID,
                        FAIR_ID = x.FAIR_ID ?? 0,
                        FILE_NAME = x.FILE_NAME ?? "-",
                        FAIR_STATEMENT_CODE = fairStatementName,
                        CUST_NAME = custName,
                        CREATED_BY = $"{x.CREATED_BY} - {createdName}",
                        CREATED_ON = x.CREATED_ON,
                        APPROVED_BY = $"{x.APPROVED_BY} - {approvedName}",
                        APPROVED_ON = x.APPROVED_ON,
                        REJECTED_BY = $"{x.REJECTED_BY} - {rejectedName}",
                        REJECTED_ON = x.REJECTED_ON,
                        REJECTED_RESULT = x.REJECTED_RESULT ?? "-",
                        BOOK_ID = x.BOOK_NO ?? "-",
                        BILL_START = x.FIRST_BILL ?? "-",
                        BILL_END = x.LAST_BILL ?? "-",
                        BILL_DATE = x.BILL_DATE,
                        STEP_ID = x.STEP_ID,
                        FAIR_DESC = x.FAIR_DESC ?? "-",
                        SUM_QTY = sum?.SUM_QTY ?? 0,
                        SUM_NETPRICE_INCVAT = sum?.SUM_NETPRICE_INCVAT ?? 0,
                        SUM_NEW_VAT_AMT = sum?.SUM_NEW_VAT_AMT ?? 0,
                        SUM_NEW_NET_PRICE_EXCVAT = sum?.SUM_NEW_NET_PRICE_EXCVAT ?? 0,
                        NEW_TOTAL_BILL = sum?.TOTAL_BILL ?? 0
                    };
                }).OrderBy(x => x.BILL_DATE == null).ThenBy(x => x.BILL_DATE).ThenBy(x => x.BOOK_ID).ThenBy(x => x.FAIR_ID).ToList();

                totalSUM_QTY = fairDataTable.Sum(x => (int?)x.SUM_QTY) ?? 0;
                totalSUM_NEW_VAT_AMT = fairDataTable.Sum(x => (decimal?)x.SUM_NEW_VAT_AMT) ?? 0;
                totalSUM_NEW_NET_PRICE_EXCVAT = fairDataTable.Sum(x => (decimal?)x.SUM_NEW_NET_PRICE_EXCVAT) ?? 0;
                totalSUM_NETPRICE_INCVAT = fairDataTable.Sum(x => (decimal?)x.SUM_NETPRICE_INCVAT) ?? 0;
                totalNEW_TOTAL_BILL = fairDataTable.Sum(x => (int?)x.NEW_TOTAL_BILL) ?? 0;

                var billDateRange = _context.UploadsFile
                   .GroupBy(u => u.FAIR_ID)
                   .Select(g => new
                   {
                       FAIR_ID = g.Key,
                       BILL_MIN = g.Min(x => x.BILL_DATE),
                       BILL_MAX = g.Max(x => x.BILL_DATE)
                   });

                List<(string BookNo, int StepId)> uploadBooks = uploadsRaw
                    .Select(u => (
                        BookNo: (u.BOOK_NO ?? "").Trim().ToLower(),
                        StepId: u.STEP_ID ?? 0
                    ))
                    .ToList();

                var fairs = (from f in fairQueryForDropdown
                             join b in billDateRange on f.FAIR_ID equals b.FAIR_ID into fb
                             from b in fb.DefaultIfEmpty()
                             orderby f.FAIR_ID descending
                             select new SelectListItem
                             {
                                 Value = f.FAIR_ID.ToString(),
                                 Text = $"{f.FAIR_ID} - {f.FAIR_DESC} - (" +
                                        ((billStartDate.HasValue || billEndDate.HasValue)
                                            ? (b != null && b.BILL_MIN != null && b.BILL_MAX != null
                                                ? $"{b.BILL_MIN:dd/MM/yyyy} - {b.BILL_MAX:dd/MM/yyyy}"
                                                : "-")
                                            : $"{f.FAIR_START_DATE:dd/MM/yyyy} - {f.FAIR_END_DATE:dd/MM/yyyy}") + ")"
                             }).ToList();

                return new UploadFairData
                {
                    selectFairItems = fairs,
                    SelectFairIds = validIds,
                    FairData = fairDataTable,
                    TotalBook = CountTotalBook(uploadBooks),
                    TotalBookImport = CountTotalBookImport(uploadBooks),
                    TotalBookApproved = CountTotalBookApproved(uploadBooks),
                    SelectedBillDate = selectedBillDate,
                    SelectedFairDate = selectedFairDate,
                    TotalSUM_QTY = totalSUM_QTY,
                    TotalSUM_NEW_VAT_AMT = totalSUM_NEW_VAT_AMT,
                    TotalSUM_NEW_NET_PRICE_EXCVAT = totalSUM_NEW_NET_PRICE_EXCVAT,
                    TotalSUM_NETPRICE_INCVAT = totalSUM_NETPRICE_INCVAT,
                    TotalNEW_TOTAL_BILL = totalNEW_TOTAL_BILL

                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in SelectFairData");
                return new UploadFairData { FairData = new List<FairDataDTO>() };
            }
        }

        public UploadFairData FilterFairDataByStatus(UploadFairData data, int? status, List<int> fairIds)
        {
            if (data == null || data.FairData == null) return data;

            // Filter by status
            if (status.HasValue && status.Value > 0)
                data.FairData = data.FairData.Where(x => x.STEP_ID == status.Value).ToList();

            // Filter by fairId
            if (fairIds != null && fairIds.Any())
            {
                data.FairData = data.FairData.Where(x => fairIds.Contains(x.FAIR_ID)).ToList();
            }

            var filteredBooks = data.FairData
                .Select(x => new { BookNo = (x.BOOK_ID ?? "").Trim().ToLower(), StepId = x.STEP_ID ?? 0 })
                .ToList();

            data.TotalBook = filteredBooks.Select(b => b.BookNo).Distinct().Count();
            data.TotalBookImport = filteredBooks.Where(b => b.StepId == 10).Select(b => b.BookNo).Distinct().Count();
            data.TotalBookApproved = filteredBooks.Where(b => b.StepId == 20).Select(b => b.BookNo).Distinct().Count();
            data.TotalBookRejected = filteredBooks.Where(b => b.StepId == 30).Select(b => b.BookNo).Distinct().Count();

            return data;
        }

        public DateTime? ParseDate(string date)  
        {
            if (string.IsNullOrEmpty(date)) return null;
            if (DateTime.TryParseExact(date, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsed))
                return parsed;
            return null;
        }

        public UploadFairData GetFileDetail(int fileId, string fileType)
        {
            var model = new UploadFairData
            {
                CurrentFileType = fileType.ToUpper()
            };

            switch (fileType.ToUpper())
            {
                case "TOTAL":
                    model.ImportTotalFile = _trackStatusRepository.GetImportTotalFiles(fileId);
                    break;
                case "ORDER":
                    model.ImportOrderFile = _trackStatusRepository.GetImportOrderFiles(fileId);
                    break;
                case "TAX":
                    model.ImportTaxFile = _trackStatusRepository.GetImportTaxFiles(fileId);
                    break;
            }

            return model;
        }

        public async Task<List<FairDataDTO>> GetExportDataAsync(List<int> fairIds,string startDate,string endDate,string billStart, string billEnd,string fairDesc,bool selectedBillDate,bool selectedFairDate)
        {

            DateTime? startF = null, endF = null, startB = null, endB = null;
            string dateFormat = "dd/MM/yyyy";

            if (selectedFairDate)
            {
          
                if (!string.IsNullOrEmpty(startDate))
                {
                    if (DateTime.TryParseExact(startDate.Trim(), dateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var sf))
                        startF = sf;
                    else
                        
                        if (DateTime.TryParse(startDate, out var sfBackup)) startF = sfBackup;
                }

                if (!string.IsNullOrEmpty(endDate))
                {
                    if (DateTime.TryParseExact(endDate.Trim(), dateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var ef))
                        endF = ef;
                    else
                        if (DateTime.TryParse(endDate, out var efBackup)) endF = efBackup;
                }
            }

            if (selectedBillDate)
            {
                if (!string.IsNullOrEmpty(billStart))
                {
                    if (DateTime.TryParseExact(billStart.Trim(), dateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var sb)) startB = sb;
                    else if (DateTime.TryParse(billStart, out var sbBackup)) startB = sbBackup;
                }

                if (!string.IsNullOrEmpty(billEnd))
                {
                    if (DateTime.TryParseExact(billEnd.Trim(), dateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var eb)) endB = eb;
                    else if (DateTime.TryParse(billEnd, out var ebBackup)) endB = ebBackup;
                }
            }


            var uploadsFiles = await _trackStatusRepository.GetUploadsFilesByMultipleFairsAsync(
                fairIds, startF, endF, startB, endB, fairDesc);

            var mainFiles = uploadsFiles.Where(f => f.FILE_NAME.Contains("TOTAL") || f.FILE_NAME.Contains("STOT")).ToList();
            var orderItemSummary = await _trackStatusRepository.GetOrderItemSummaryAsync();
            var filesTotalList = await _trackStatusRepository.GetImportTotalFilesAsync();

            var result = mainFiles.Select(totalFile =>
            {
                var bookId = totalFile.BOOK_NO;
                var fairId = totalFile.FAIR_ID;
                var createdTime = totalFile.CREATED_ON ?? DateTime.MinValue;

                var orderFile = uploadsFiles.FirstOrDefault(f =>
                     f.BOOK_NO == bookId &&
                     f.FAIR_ID == fairId &&
                     Math.Abs((f.CREATED_ON.Value - createdTime).TotalSeconds) <= 1 &&
                     (f.FILE_NAME.Contains("ORDER") || f.FILE_NAME.Contains("SORD"))); 

                var taxFile = uploadsFiles.FirstOrDefault(f =>
                    f.BOOK_NO == bookId &&
                    (f.FILE_NAME.Contains("TAX") || f.FILE_NAME.Contains("STAX")));

                var dataFileId = orderFile?.FILE_ID ?? 0;
                decimal sumNewNetPriceExcVat = 0;

                if (dataFileId != 0)
                {
                    orderItemSummary.TryGetValue(dataFileId, out sumNewNetPriceExcVat);
                }

                var bookTotalList = filesTotalList.Where(t =>
                    t.FILE_ID == dataFileId || t.FILE_ID == totalFile.FILE_ID).ToList();


                return new FairDataDTO
                {
                    FAIR_ID = totalFile.FAIR_ID ?? 0,
                    FAIR_DESC = totalFile.FairData?.FAIR_DESC ?? "-",
                    STEP_ID = totalFile.STEP_ID,
                    BOOK_ID = bookId,
                    FAIR_STATEMENT_CODE = totalFile.FAIR_STATEMENT_CODE ?? "-",
                    CUSTID = totalFile.CUSTID ?? "-",
                    CREATED_ON = totalFile.CREATED_ON,
                    BILL_DATE = totalFile.BILL_DATE,
                    TOTAL_BILL = totalFile.TOTAL_BILL ?? 0,
                    BILL_NO_EXCVAT = bookTotalList.Count(o => string.IsNullOrEmpty(o.BILL_TAX_ID)),
                    QTY_EXCVAT = bookTotalList.Where(o => string.IsNullOrEmpty(o.BILL_TAX_ID)).Sum(o => o.TOTAL_QTY ?? 0),
                    TOTAL_AMT_EXCVAT = totalFile.TOTAL_AMT_EXCVAT ?? 0,
                    TOTAL_QTY = totalFile.TOTAL_QTY ?? 0,
                    TOTAL_AMOUNT = totalFile.TOTAL_AMOUNT ?? 0,
                    TOTAL_AMOUNT_BEFORE_VAT = sumNewNetPriceExcVat,
                    BILL_TAX_ID = (totalFile.TOTAL_BILLTAX ?? 0).ToString(),
                    TOTAL_QTY_BILLTAX = totalFile.TOTAL_QTY_BILLTAX ?? 0,
                    SUM_AMT_BILLTAX = totalFile.SUM_AMT_BILLTAX ?? 0,
                    SUM_EXCAMT_BILLTAX = taxFile?.SUM_EXCAMT_BILLTAX ?? 0
                };
            })
           .OrderBy(x => x.BILL_DATE == null) 
           .ThenBy(x => x.BILL_DATE)
           .ThenBy(x => x.BOOK_ID)
           .ThenBy(x => x.FAIR_ID)
           .ToList();


            return result;
        }

        public byte[] ExportSummaryDataToExcel(List<FairDataDTO> data, int totalSUM_QTY, decimal totalSUM_NEW_VAT_AMT,
    decimal totalSUM_NEW_NET_PRICE_EXCVAT, decimal totalSUM_NETPRICE_INCVAT, int totalNEW_TOTAL_BILL)
        {
            using (var workbook = new ClosedXML.Excel.XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Sheet1");

                // Headers
                var headers = new string[] { "INVOICE NO./F.Bill-L.Bill", "Qty", "SumAmt Excvat", "VAT", "SumAmt Incvat" };
                for (int i = 0; i < headers.Length; i++)
                {
                    var cell = worksheet.Cell(1, i + 1);
                    cell.Value = headers[i];
                    cell.Style.Fill.BackgroundColor = ClosedXML.Excel.XLColor.AliceBlue;
                    cell.Style.Font.Bold = true;
                    cell.Style.Border.OutsideBorder = ClosedXML.Excel.XLBorderStyleValues.Thin;
                    cell.Style.Alignment.Horizontal = ClosedXML.Excel.XLAlignmentHorizontalValues.Center;
                }

                int row = 2;
                var displayData = data
                    .Where(f => f.FILE_NAME != null && f.FILE_NAME.ToUpper().Contains("ORDER"))
                    .OrderBy(x => x.BILL_DATE)
                    .ThenBy(x => x.BOOK_ID)
                    .ToList();

                foreach (var item in displayData)
                {
                    var totalFile = data
                    .Where(f => f.BOOK_ID == item.BOOK_ID &&
                                f.FAIR_ID == item.FAIR_ID &&
                                f.FILE_NAME.ToUpper().Contains("TOTAL") &&
                                f.FILE_ID < item.FILE_ID)
                    .OrderByDescending(f => f.FILE_ID)
                    .FirstOrDefault();


                    if (totalFile == null)
                    {
                        totalFile = data.FirstOrDefault(f =>
                            f.BOOK_ID == item.BOOK_ID &&
                            f.FAIR_ID == item.FAIR_ID &&
                            f.FILE_NAME.ToUpper().Contains("TOTAL") &&
                            Math.Abs(f.FILE_ID - item.FILE_ID) <= 2);
                    }

                    string rawStart = totalFile?.BILL_START ?? item.BILL_START ?? "0";
                    string rawEnd = totalFile?.BILL_END ?? item.BILL_END ?? "0";

                    string formattedStart = int.TryParse(rawStart, out int s) ? s.ToString("D4") : rawStart;
                    string formattedEnd = int.TryParse(rawEnd, out int e) ? e.ToString("D4") : rawEnd;

                    string invoiceDisplay = $"{item.BOOK_ID}/{formattedStart}-{formattedEnd}";
                    worksheet.Cell(row, 1).Value = invoiceDisplay;

                    var qtyCell = worksheet.Cell(row, 2);
                    qtyCell.Value = item.SUM_QTY;
                    qtyCell.Style.NumberFormat.Format = "#,##0";

                    worksheet.Cell(row, 3).Value = item.SUM_NEW_NET_PRICE_EXCVAT;
                    worksheet.Cell(row, 4).Value = item.SUM_NEW_VAT_AMT;
                    worksheet.Cell(row, 5).Value = item.SUM_NETPRICE_INCVAT;


                    var numRange = worksheet.Range(row, 2, row, 5);
                    numRange.Style.Alignment.Horizontal = ClosedXML.Excel.XLAlignmentHorizontalValues.Right;


                    worksheet.Range(row, 3, row, 5).Style.NumberFormat.Format = "#,##0.00";

                    var rowRange = worksheet.Range(row, 1, row, 5);
                    rowRange.Style.Border.OutsideBorder = ClosedXML.Excel.XLBorderStyleValues.Thin;
                    rowRange.Style.Border.InsideBorder = ClosedXML.Excel.XLBorderStyleValues.Thin;
                    worksheet.Range(row, 1, row, 1).Style.Alignment.Horizontal = ClosedXML.Excel.XLAlignmentHorizontalValues.Center;

                    row++;
                }


                var summaryRange = worksheet.Range(row, 1, row, 1);
                summaryRange.Merge().Value = "รวม";
                summaryRange.Style.Font.Bold = true;
                summaryRange.Style.Alignment.Horizontal = ClosedXML.Excel.XLAlignmentHorizontalValues.Center;

                worksheet.Cell(row, 2).Value = totalSUM_QTY;
                worksheet.Cell(row, 2).Style.NumberFormat.Format = "#,##0"; // Integer Format

                worksheet.Cell(row, 3).Value = totalSUM_NEW_NET_PRICE_EXCVAT;
                worksheet.Cell(row, 4).Value = totalSUM_NEW_VAT_AMT;
                worksheet.Cell(row, 5).Value = totalSUM_NETPRICE_INCVAT;
                worksheet.Range(row, 3, row, 5).Style.NumberFormat.Format = "#,##0.00"; // Decimal Format

                var totalRowRange = worksheet.Range(row, 1, row, 5);
                totalRowRange.Style.Font.Bold = true;
                totalRowRange.Style.Fill.BackgroundColor = ClosedXML.Excel.XLColor.FromHtml("#9DD9F3");
                totalRowRange.Style.Border.OutsideBorder = ClosedXML.Excel.XLBorderStyleValues.Thin;
                totalRowRange.Style.Border.InsideBorder = ClosedXML.Excel.XLBorderStyleValues.Thin;
                worksheet.Range(row, 2, row, 5).Style.Alignment.Horizontal = ClosedXML.Excel.XLAlignmentHorizontalValues.Right;

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return stream.ToArray();
                }
            }
        }

        public byte[] ExportDetailDataToExcel(List<FairDataDTO> data)
        {
            using (var workbook = new ClosedXML.Excel.XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Sheet1");

                // Headers
                string[] mainHeaders = { "FairID", "Fair Name", "BookID", "Statement Code", "Cust No", "Bill Date"};
                for (int i = 0; i < mainHeaders.Length; i++)
                {
                    var cell = worksheet.Cell(1, i + 1);
                    cell.Value = mainHeaders[i];
                    worksheet.Range(1, i + 1, 3, i + 1).Merge();
                }


                var head1 = worksheet.Range(1, 7, 1, 9);
                head1.Merge().Value = "ใบกำกับภาษีอย่างย่อ";
                head1.Style.Fill.BackgroundColor = XLColor.FromHtml("#BEA9DF");


                var head2 = worksheet.Range(1, 10, 1, 13);
                head2.Merge().Value = "ใบกำกับภาษีเต็มรูปแบบ";
                head2.Style.Fill.BackgroundColor = XLColor.FromHtml("#9DCAEB");


                var head3 = worksheet.Range(1, 14, 1, 17);
                head3.Merge().Value = "รวมใบกำกับภาษี";
                head3.Style.Fill.BackgroundColor = XLColor.FromHtml("#AEDCAE");

                var statusHeader = worksheet.Cell(1, 18);
                statusHeader.Value = "Status";
                worksheet.Range(1, 18, 3, 18).Merge();


                SetSubHeader(worksheet, 2, 7, "Bill No", "#E6D1F2", true);
                SetSubHeader(worksheet, 2, 8, "Qty", "#E6D1F2", true);
                SetSubHeader(worksheet, 2, 9, "SumAmt IncVat", "#E6D1F2", true);


                SetSubHeader(worksheet, 2, 10, "Bill No", "#C3EEFA", true);
                SetSubHeader(worksheet, 2, 11, "Qty", "#C3EEFA", true);
                SetSubHeader(worksheet, 2, 12, "SumAmt ExcVat", "#C3EEFA", true);
                SetSubHeader(worksheet, 2, 13, "SumAmt IncVat", "#C3EEFA", true);


                SetSubHeader(worksheet, 2, 14, "Bill No", "#CDEBC5", true);
                SetSubHeader(worksheet, 2, 15, "Qty", "#CDEBC5", true);
                SetSubHeader(worksheet, 2, 16, "SumAmt ExcVat", "#CDEBC5", true);
                SetSubHeader(worksheet, 2, 17, "SumAmt IncVat", "#CDEBC5", true);

                var allHeaderRange = worksheet.Range(1, 1, 3, 18);
                allHeaderRange.Style.Font.Bold = true;
                allHeaderRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                allHeaderRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                allHeaderRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                allHeaderRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;

                int row = 4;

                foreach (var item in data)
                {
                    worksheet.Cell(row, 1).Value = item.FAIR_ID;
                    worksheet.Cell(row, 2).Value = item.FAIR_DESC;
                    worksheet.Cell(row, 3).Value = item.BOOK_ID;
                    worksheet.Cell(row, 4).Value = item.FAIR_STATEMENT_CODE;
                    worksheet.Cell(row, 5).Value = item.CUSTID;
                    worksheet.Cell(row, 6).Value = item.BILL_DATE;
                    worksheet.Cell(row, 6).Style.NumberFormat.Format = "dd/MM/yyyy";

                    var rangePart1 = worksheet.Range(row, 7, row, 9);
                    rangePart1.Style.Fill.BackgroundColor = XLColor.FromHtml("#E6D1F2");
                    worksheet.Cell(row, 7).Value = item.BILL_NO_EXCVAT;
                    worksheet.Cell(row, 8).Value = item.QTY_EXCVAT;
                    worksheet.Cell(row, 9).Value = item.TOTAL_AMT_EXCVAT;

                    var rangePart2 = worksheet.Range(row, 10, row, 13);
                    rangePart2.Style.Fill.BackgroundColor = XLColor.FromHtml("#C3EEFA");
                    if (long.TryParse(item.BILL_TAX_ID, out long taxIdNum))
                    {
                        worksheet.Cell(row, 10).Value = taxIdNum; 
                    }
                    else
                    {
                        worksheet.Cell(row, 10).Value = 0; 
                    }
                    worksheet.Cell(row, 11).Value = item.TOTAL_QTY_BILLTAX;
                    worksheet.Cell(row, 12).Value = item.SUM_EXCAMT_BILLTAX;
                    worksheet.Cell(row, 13).Value = item.SUM_AMT_BILLTAX;

                    var rangePart3 = worksheet.Range(row, 14, row, 17);
                    rangePart3.Style.Fill.BackgroundColor = XLColor.FromHtml("CDEBC5");
                    worksheet.Cell(row, 14).Value = item.TOTAL_BILL;
                    worksheet.Cell(row, 15).Value = item.TOTAL_QTY;
                    worksheet.Cell(row, 16).Value = item.TOTAL_AMOUNT_BEFORE_VAT;
                    worksheet.Cell(row, 17).Value = item.TOTAL_AMOUNT;

                    string statusText = item.STEP_ID switch
                    {
                        10 => "ยังไม่อนุมัติ",
                        20 => "อนุมัติแล้ว",
                        30 => "Rejected"

                    };

                    worksheet.Cell(row, 18).Value = statusText;

                    var rowRange = worksheet.Range(row, 1, row, 18);
                    rowRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    rowRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;

                    int[] centerCols = { 1, 2, 3, 4, 5, 6, 18 };
                    foreach (var col in centerCols)
                    {
                        worksheet.Cell(row, col).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    }


                    int[] intCols = { 7, 8, 10, 11, 14, 15 };
                    foreach (var col in intCols)
                    {
                        var cell = worksheet.Cell(row, col);
                        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                        cell.Style.NumberFormat.Format = "#,##0"; // Integer Format
                    }

                    int[] decimalCols = { 9, 12, 13, 16, 17 };
                    foreach (var col in decimalCols)
                    {
                        var cell = worksheet.Cell(row, col);
                        cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                        cell.Style.NumberFormat.Format = "#,##0.00"; // Integer Format
                    }

                    row++;
                }


                var totalLabelRange = worksheet.Range(row, 1, row, 6);
                totalLabelRange.Merge().Value = "รวม";
                totalLabelRange.Style.Font.Bold = true;
                totalLabelRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;


                var sumPart1 = worksheet.Range(row, 7, row, 9);
                sumPart1.Style.Fill.BackgroundColor = XLColor.FromHtml("#E6D1F2");
                worksheet.Cell(row, 7).Value = data.Sum(x => (long?)x.BILL_NO_EXCVAT ?? 0);
                worksheet.Cell(row, 8).Value = data.Sum(x => (long?)x.QTY_EXCVAT ?? 0);
                worksheet.Cell(row, 9).Value = data.Sum(x => (decimal?)x.TOTAL_AMT_EXCVAT ?? 0m);


                var sumPart2 = worksheet.Range(row, 10, row, 13);
                sumPart2.Style.Fill.BackgroundColor = XLColor.FromHtml("#C3EEFA");
                worksheet.Cell(row, 10).Value = data.Sum(x => {
                    long.TryParse(x.BILL_TAX_ID, out long val);
                    return (long?)val ?? 0;
                });
                worksheet.Cell(row, 11).Value = data.Sum(x => (long?)x.TOTAL_QTY_BILLTAX ?? 0);
                worksheet.Cell(row, 12).Value = data.Sum(x => (decimal?)x.SUM_EXCAMT_BILLTAX ?? 0m);
                worksheet.Cell(row, 13).Value = data.Sum(x => (decimal?)x.SUM_AMT_BILLTAX ?? 0m);


                var sumPart3 = worksheet.Range(row, 14, row, 17);
                sumPart3.Style.Fill.BackgroundColor = XLColor.FromHtml("#CDEBC5");
                worksheet.Cell(row, 14).Value = data.Sum(x => (long?)x.TOTAL_BILL ?? 0);
                worksheet.Cell(row, 15).Value = data.Sum(x => (long?)x.TOTAL_QTY ?? 0);
                worksheet.Cell(row, 16).Value = data.Sum(x => (decimal?)x.TOTAL_AMOUNT_BEFORE_VAT ?? 0m);
                worksheet.Cell(row, 17).Value = data.Sum(x => (decimal?)x.TOTAL_AMOUNT ?? 0m);


                var totalRowRange = worksheet.Range(row, 1, row, 18);
                totalRowRange.Style.Font.Bold = true;
                totalRowRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                totalRowRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;

                int[] sumIntCols = { 7, 8, 10, 11, 14, 15 };
                foreach (var col in sumIntCols)
                {
                    worksheet.Cell(row, col).Style.NumberFormat.Format = "#,##0";
                    worksheet.Cell(row, col).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                }

                int[] sumDecimalCols = { 9, 12, 13, 16, 17 };

                foreach (var col in sumDecimalCols)
                {
                    worksheet.Cell(row, col).Style.NumberFormat.Format = "#,##0.00";
                    worksheet.Cell(row, col).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                }

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return stream.ToArray();
                }
            }
        }
        private void SetSubHeader(IXLWorksheet ws, int row, int col, string value, string hexColor, bool mergeVertical = false)
        {
            var cell = ws.Cell(row, col);
            cell.Value = value;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml(hexColor);
            if (mergeVertical)
            {
                ws.Range(row, col, row + 1, col).Merge();
            }
        }
    }
}
