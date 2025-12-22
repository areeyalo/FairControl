using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using FairControlManagement.Controllers;
using FairControlManagement.Data;
using FairControlManagement.DTO;
using FairControlManagement.Interfaces;
using FairControlManagement.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace FairControlManagement.Repositories
{
    public class TrackStatusRepository : ITrackStatusRepository
    {
        private readonly fairdatabaseContext _context;
        private readonly ILogger<TrackStatusRepository> _logger;
        private readonly IMasterDataServices _masterDataServices;

        public TrackStatusRepository(fairdatabaseContext context, IMasterDataServices masterDataServices, ILogger<TrackStatusRepository> logger)
        {
            _context = context;
            _masterDataServices = masterDataServices;
            _logger = logger;
        }

        public List<FairDataDTO> GetFairData(DateTime startDate, DateTime endDate,out int totalSUM_QTY,
            out decimal totalSUM_NEW_VAT_AMT,out decimal totalSUM_NEW_NET_PRICE_EXCVAT,out decimal totalSUM_NETPRICE_INCVAT,out int totalNEW_TOTAL_BILL)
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

                var orderItemSummary = (
                    from uf in _context.UploadsFile
                    join o in _context.ImportOrderFile on uf.FILE_ID equals o.FILE_ID
                    join ot in _context.ImportOrderItem on o.ORD_DETAIL_ID equals ot.ORD_DETAIL_ID
                    group ot by uf.FILE_ID into g
                    select new
                    {
                        FILE_ID = g.Key,
                        SUM_QTY = g.Sum(x => (int?)x.QTY) ?? 0,
                        SUM_NEW_VAT_AMT = g.Sum(x => (decimal?)x.NEW_VAT_AMT) ?? 0,
                        SUM_NEW_NET_PRICE_EXCVAT = g.Sum(x => (decimal?)x.NEW_NET_PRICE_EXCVAT) ?? 0,
                        SUM_NEW_NET_PRICE_INCVAT = g.Sum(x => (decimal?)x.NET_PRICE_INCVAT) ?? 0,
                        NEW_TOTAL_BILL = g.Select(x => x.BILL_NO).Distinct().Count()
                    }).ToList().ToDictionary(x => x.FILE_ID, x => x);

                var uploads = (
                    from f in _context.UploadsFile
                    join fair in _context.FairData on f.FAIR_ID equals fair.FAIR_ID
                    join createdEmp in _context.UsersName on f.CREATED_BY equals createdEmp.EMP_ID into createdEmpGroup
                    from createdEmp in createdEmpGroup.DefaultIfEmpty()
                    join approvedEmp in _context.UsersName on f.APPROVED_BY equals approvedEmp.EMP_ID into approvedEmpGroup
                    from approvedEmp in approvedEmpGroup.DefaultIfEmpty()
                    join rejectedEmp in _context.UsersName on f.REJECTED_BY equals rejectedEmp.EMP_ID into rejectedEmpGroup
                    from rejectedEmp in rejectedEmpGroup.DefaultIfEmpty()
                    where f.FILE_STATUS != "E" &&
                          f.FAIR_ID.HasValue &&
                          fair.FAIR_START_DATE <= endDate &&
                          fair.FAIR_END_DATE >= startDate
                    select new { File = f, Fair = fair, CreatedEmp = createdEmp, ApprovedEmp = approvedEmp, RejectedEmp = rejectedEmp }
                ).AsNoTracking().ToList();

                var fairDataTable = uploads.Select(x =>
                {
                    var f = x.File;
                    var fair = x.Fair;

                    orderItemSummary.TryGetValue(f.FILE_ID, out var summary);

                    string fairCode = (f.FAIR_STATEMENT_CODE ?? "").Trim().ToLower();
                    string fairName = statementDict.ContainsKey(fairCode)
                        ? $"{fairCode} - {statementDict[fairCode]}"
                        : f.FAIR_STATEMENT_CODE ?? "-";

                    string custKey = f.CUSTID?.Trim(); 
                    string custName = !string.IsNullOrEmpty(custKey) && customersDict.TryGetValue(custKey, out var cName)
                        ? $"{custKey} - {cName}"
                        : custKey ?? "-";


                    string createdName = x.CreatedEmp != null ? $"{x.CreatedEmp.EMP_NAME} {x.CreatedEmp.EMP_SURNAME}" : "";
                    string approvedName = x.ApprovedEmp != null ? $"{x.ApprovedEmp.EMP_NAME} {x.ApprovedEmp.EMP_SURNAME}" : "";
                    string rejectedName = x.RejectedEmp != null ? $"{x.RejectedEmp.EMP_NAME} {x.RejectedEmp.EMP_SURNAME}" : "";

                    return new FairDataDTO
                    {
                        FILE_ID = f.FILE_ID,
                        FAIR_ID = f.FAIR_ID ?? 0,
                        FILE_NAME = f.FILE_NAME ?? "-",
                        FAIR_STATEMENT_CODE = fairName,
                        CUST_NAME = custName,
                        APPROVED_BY = $"{f.APPROVED_BY} - {approvedName}",
                        APPROVED_ON = f.APPROVED_ON,
                        BOOK_ID = f.BOOK_NO ?? "-",
                        CREATED_BY = $"{f.CREATED_BY} - {createdName}",
                        CREATED_ON = f.CREATED_ON,
                        REJECTED_BY = $"{f.REJECTED_BY} - {rejectedName}",
                        REJECTED_ON = f.REJECTED_ON,
                        REJECTED_RESULT = f.REJECTED_RESULT ?? "-",
                        BILL_DATE = f.BILL_DATE,
                        STEP_ID = f.STEP_ID,
                        FAIR_DESC = fair.FAIR_DESC ?? "-",
                        SUM_QTY = summary?.SUM_QTY ?? 0,
                        SUM_NEW_VAT_AMT = summary?.SUM_NEW_VAT_AMT ?? 0,
                        SUM_NEW_NET_PRICE_EXCVAT = summary?.SUM_NEW_NET_PRICE_EXCVAT ?? 0,
                        SUM_NETPRICE_INCVAT = summary?.SUM_NEW_NET_PRICE_INCVAT ?? 0,
                        NEW_TOTAL_BILL = summary?.NEW_TOTAL_BILL ?? 0,

                    };
                })
                    .OrderBy(x => x.BILL_DATE == null)
                    .ThenBy(x => x.BILL_DATE)
                    .ThenBy(x =>
                    {
                        return int.TryParse(x.BOOK_ID?.Trim(), out var n) ? n : int.MaxValue;
                    }).ToList();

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

        public List<SelectListItem> GetFairs(DateTime? startDate = null, DateTime? endDate = null, string fairDesc = "")
        {
            try
            {
                var fairsQuery = _context.FairData
                    .Where(f => _context.UploadsFile.Any(u => u.FAIR_ID == f.FAIR_ID))
                    .AsQueryable();

                if (startDate.HasValue)
                    fairsQuery = fairsQuery.Where(f => f.FAIR_END_DATE >= startDate.Value);
                if (endDate.HasValue)
                    fairsQuery = fairsQuery.Where(f => f.FAIR_START_DATE <= endDate.Value);
                if (!string.IsNullOrEmpty(fairDesc))
                    fairsQuery = fairsQuery.Where(f => f.FAIR_DESC.Contains(fairDesc));

                return fairsQuery
                    .OrderByDescending(f => f.FAIR_ID)
                    .Select(f => new SelectListItem
                    {
                        Value = f.FAIR_ID.ToString(),
                        Text = $"{f.FAIR_ID} - {f.FAIR_DESC} - ({f.FAIR_START_DATE:dd/MM/yyyy} - {f.FAIR_END_DATE:dd/MM/yyyy})"
                    }).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetFairs");
                return new List<SelectListItem>();
            }
        }

        public List<SelectListItem> GetFairsByBillDate(DateTime? billStart = null, DateTime? billEnd = null, string fairDesc = "")
        {
            try
            {
                var query = _context.FairData.AsQueryable();


                if (billStart.HasValue && billEnd.HasValue)
                {
                    query = query.Where(f =>
                        _context.UploadsFile.Any(u =>
                            u.FAIR_ID == f.FAIR_ID &&
                            u.BILL_DATE >= billStart.Value &&
                            u.BILL_DATE <= billEnd.Value
                        )
                    );
                }

                if (!string.IsNullOrEmpty(fairDesc))
                {
                    query = query.Where(f => f.FAIR_DESC.Contains(fairDesc));
                }

                var fairList = query
                    .Select(f => new
                    {
                        f.FAIR_ID,
                        f.FAIR_DESC,
                        BillStart = _context.UploadsFile
                            .Where(u => u.FAIR_ID == f.FAIR_ID)
                            .Min(u => (DateTime?)u.BILL_DATE),
                        BillEnd = _context.UploadsFile
                            .Where(u => u.FAIR_ID == f.FAIR_ID)
                            .Max(u => (DateTime?)u.BILL_DATE)
                    })
                    .OrderByDescending(f => f.FAIR_ID)
                    .ToList();

                return fairList.Select(f => new SelectListItem
                {
                    Value = f.FAIR_ID.ToString(),
                    Text = $"{f.FAIR_ID} - {f.FAIR_DESC} - ({f.BillStart:dd/MM/yyyy} - {f.BillEnd:dd/MM/yyyy})"
                }).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetFairsByBillDate");
                return new List<SelectListItem>();
            }
        }


        public int GetTotalBookIndex(DateTime startDate, DateTime endDate)
        {
            var uploadBooks = (
                from u in _context.UploadsFile
                join f in _context.FairData on u.FAIR_ID equals f.FAIR_ID
                where u.FILE_STATUS != "E"
                      && u.FILE_STATUS != "U"
                      && f.FAIR_START_DATE <= endDate
                      && f.FAIR_END_DATE >= startDate
                select (u.BOOK_NO ?? "").Trim().ToLower()
            ).Distinct().Count();

            return uploadBooks;
        }

        public int GetTotalBookImportIndex(DateTime startDate, DateTime endDate)
        {
            var uploadBooks = (
                from u in _context.UploadsFile
                join f in _context.FairData on u.FAIR_ID equals f.FAIR_ID
                where u.FILE_STATUS != "E"
                      && u.FILE_STATUS != "U"
                      && f.FAIR_START_DATE <= endDate
                      && f.FAIR_END_DATE >= startDate
                      && u.STEP_ID == 10
                select (u.BOOK_NO ?? "").Trim().ToLower()
            ).Distinct().Count();

            return uploadBooks;
        }

        public int GetTotalBookApprovedIndex(DateTime startDate, DateTime endDate)
        {
            var uploadBooks = (
                from u in _context.UploadsFile
                join f in _context.FairData on u.FAIR_ID equals f.FAIR_ID
                where u.FILE_STATUS != "E"
                      && u.FILE_STATUS != "U"
                      && f.FAIR_START_DATE <= endDate
                      && f.FAIR_END_DATE >= startDate
                      && u.STEP_ID == 20
                select (u.BOOK_NO ?? "").Trim().ToLower()
            ).Distinct().Count();

            return uploadBooks;
        }



        public UploadFairData SelectFairData(int? fairId, string startDate, string endDate, string billStart, string billEnd, string fairDesc, bool selectedBillDate, 
            bool selectedFairDate,out int totalSUM_QTY,out decimal totalSUM_NEW_VAT_AMT, out decimal totalSUM_NEW_NET_PRICE_EXCVAT, out decimal totalSUM_NETPRICE_INCVAT, out int totalNEW_TOTAL_BILL)
        {
            totalSUM_QTY = 0;
            totalSUM_NEW_VAT_AMT = 0;
            totalSUM_NEW_NET_PRICE_EXCVAT = 0;
            totalSUM_NETPRICE_INCVAT = 0;
            totalNEW_TOTAL_BILL = 0;
            try
            {
                int selectedFairId = fairId ?? 0;

                DateTime defaultStartDate = DateTime.Now.AddMonths(-1);
                DateTime defaultEndDate = DateTime.Now;

                DateTime? fairStart = ParseDate(startDate);
                DateTime? fairEnd = ParseDate(endDate);

                DateTime fairStartValue = fairStart ?? defaultStartDate;
                DateTime fairEndValue = fairEnd ?? defaultEndDate;

                DateTime? billStartDate = ParseDate(billStart);
                DateTime? billEndDate = ParseDate(billEnd);

                bool searchByBillDate = billStartDate.HasValue && billEndDate.HasValue;

                var uploadQuery = _context.UploadsFile.Where(u => u.FILE_STATUS != "E");

                var fairQuery = _context.FairData.AsQueryable();

                var billDateRange = _context.UploadsFile
                    .GroupBy(u => u.FAIR_ID)
                    .Select(g => new
                    {
                        FAIR_ID = g.Key,
                        BILL_MIN = g.Min(x => x.BILL_DATE),
                        BILL_MAX = g.Max(x => x.BILL_DATE)
                    });

                var fairQueryForDropdown = _context.FairData
                    .Where(f => _context.UploadsFile.Any(u => u.FAIR_ID == f.FAIR_ID));

                if (selectedBillDate && billStartDate.HasValue && billEndDate.HasValue)
                {
                    fairQueryForDropdown = fairQueryForDropdown.Where(f =>
                        _context.UploadsFile.Any(u =>
                            u.FAIR_ID == f.FAIR_ID &&
                            u.BILL_DATE >= billStartDate &&
                            u.BILL_DATE <= billEndDate
                        ));
                }
                else if (selectedFairDate && fairStart.HasValue && fairEnd.HasValue)
                {
                    fairQueryForDropdown = fairQueryForDropdown.Where(f =>
                        f.FAIR_START_DATE <= fairEndValue &&
                        f.FAIR_END_DATE >= fairStartValue
                    );
                }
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

                if (selectedFairId > 0)
                {
                    uploadQuery = uploadQuery.Where(u => u.FAIR_ID == selectedFairId);
                }

                var orderItemSummary = (
                    from uf in _context.UploadsFile
                    join o in _context.ImportOrderFile on uf.FILE_ID equals o.FILE_ID
                    join ot in _context.ImportOrderItem on o.ORD_DETAIL_ID equals ot.ORD_DETAIL_ID
                    group ot by uf.FILE_ID into g
                    select new
                    {
                        FILE_ID = g.Key,
                        SUM_QTY = g.Sum(x => (int?)x.QTY) ?? 0,
                        SUM_NETPRICE_INCVAT = g.Sum(x => (decimal?)x.NET_PRICE_INCVAT) ?? 0,
                        SUM_NEW_VAT_AMT = g.Sum(x => (decimal?)x.NEW_VAT_AMT) ?? 0,
                        SUM_NEW_NET_PRICE_EXCVAT = g.Sum(x => (decimal?)x.NEW_NET_PRICE_EXCVAT) ?? 0,
                        TOTAL_BILL = g.Select(x => x.BILL_NO).Distinct().Count()
                    }
                ).ToDictionary(x => x.FILE_ID, x => x);

                var uploads = (
                    from u in uploadQuery
                    join f in _context.FairData on u.FAIR_ID equals f.FAIR_ID into fairGroup
                    from f in fairGroup.DefaultIfEmpty()
                    join createdEmp in _context.UsersName on u.CREATED_BY equals createdEmp.EMP_ID into createdGroup
                    from createdEmp in createdGroup.DefaultIfEmpty()
                    join approvedEmp in _context.UsersName on u.APPROVED_BY equals approvedEmp.EMP_ID into approvedGroup
                    from approvedEmp in approvedGroup.DefaultIfEmpty()
                    join rejectedEmp in _context.UsersName on u.REJECTED_BY equals rejectedEmp.EMP_ID into rejectedGroup
                    from rejectedEmp in rejectedGroup.DefaultIfEmpty()
                    select new
                    {
                        u,
                        f,
                        createdEmp,
                        approvedEmp,
                        rejectedEmp
                    }
                ).ToList();

                var customersDict = _masterDataServices.GetCustomersDict();
                var statementDict = _masterDataServices.GetStatementDict();

                var fairDataTable = uploads
                    .Select(x =>
                    {
                        orderItemSummary.TryGetValue(x.u.FILE_ID, out var sum);

                        var fairCode = (x.u.FAIR_STATEMENT_CODE ?? "").Trim().ToLower();
                        string fairStatementName = statementDict.ContainsKey(fairCode)
                            ? $"{fairCode} - {statementDict[fairCode]}"
                            : x.u.FAIR_STATEMENT_CODE ?? "-";

                        string custName = customersDict.ContainsKey(x.u.CUSTID)
                            ? $"{x.u.CUSTID} - {customersDict[x.u.CUSTID]}"
                            : x.u.CUSTID ?? "-";

                        string createdName = x.createdEmp != null
                            ? $"{x.createdEmp.EMP_NAME} {x.createdEmp.EMP_SURNAME}"
                            : "";

                        string approvedName = x.approvedEmp != null
                            ? $"{x.approvedEmp.EMP_NAME} {x.approvedEmp.EMP_SURNAME}"
                            : "";

                        string rejectedName = x.rejectedEmp != null
                            ? $"{x.rejectedEmp.EMP_NAME} {x.rejectedEmp.EMP_SURNAME}"
                            : "";

                        return new FairDataDTO
                        {
                            FILE_ID = x.u.FILE_ID,
                            FAIR_ID = x.u.FAIR_ID ?? 0,
                            FILE_NAME = x.u.FILE_NAME ?? "-",
                            FAIR_STATEMENT_CODE = fairStatementName,
                            CUST_NAME = custName,
                            CREATED_BY = $"{x.u.CREATED_BY} - {createdName}",
                            CREATED_ON = x.u.CREATED_ON,
                            APPROVED_BY = $"{x.u.APPROVED_BY} - {approvedName}",
                            APPROVED_ON = x.u.APPROVED_ON,
                            REJECTED_BY = $"{x.u.REJECTED_BY} - {rejectedName}",
                            REJECTED_ON = x.u.REJECTED_ON,
                            REJECTED_RESULT = x.u.REJECTED_RESULT ?? "-",
                            BOOK_ID = x.u.BOOK_NO ?? "-",
                            BILL_DATE = x.u.BILL_DATE,
                            STEP_ID = x.u.STEP_ID,
                            FAIR_DESC = x.f != null ? x.f.FAIR_DESC ?? "-" : "-",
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
                    .ToList();

                totalSUM_QTY = fairDataTable.Sum(x => (int?)x.SUM_QTY) ?? 0;
                totalSUM_NEW_VAT_AMT = fairDataTable.Sum(x => (decimal?)x.SUM_NEW_VAT_AMT) ?? 0;
                totalSUM_NEW_NET_PRICE_EXCVAT = fairDataTable.Sum(x => (decimal?)x.SUM_NEW_NET_PRICE_EXCVAT) ?? 0;
                totalSUM_NETPRICE_INCVAT = fairDataTable.Sum(x => (decimal?)x.SUM_NETPRICE_INCVAT) ?? 0;
                totalNEW_TOTAL_BILL = fairDataTable.Sum(x => (int?)x.NEW_TOTAL_BILL) ?? 0;

                List<(string BookNo, int StepId)> uploadBooks = uploads
                    .Select(u => ((string)(u.u.BOOK_NO ?? "").Trim().ToLower(), (int)(u.u.STEP_ID ?? 0)))
                    .Select(t => (BookNo: t.Item1, StepId: t.Item2))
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
                    SelectFairId = fairId,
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
                return new UploadFairData
                {
                    selectFairItems = new List<SelectListItem>(),
                    FairData = new List<FairDataDTO>()                 
                };
            }
        }


        public int CountTotalBook(List<(string BookNo, int StepId)> uploadBooks)
        {
            return uploadBooks
                .Select(b => b.BookNo)
                .Distinct()
                .Count();
        }

        public int CountTotalBookImport(List<(string BookNo, int StepId)> uploadBooks)
        {
            return uploadBooks
                .Where(b => b.StepId == 10)
                .Select(b => b.BookNo)
                .Distinct()
                .Count();
        }

        public int CountTotalBookApproved(List<(string BookNo, int StepId)> uploadBooks)
        {
            return uploadBooks
                .Where(b => b.StepId == 20)
                .Select(b => b.BookNo)
                .Distinct()
                .Count();
        }
        private DateTime? ParseDate(string date)
        {
            if (string.IsNullOrEmpty(date)) return null;
            if (DateTime.TryParseExact(date, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsed))
                return parsed;
            return null;
        }

        public List<ImportTotalFile> GetImportTotalFiles(int fileId)
        {
            return _context.ImportTotalFile
                .Where(t => t.FILE_ID == fileId)
                .ToList();
        }

        public List<ImportOrderFile> GetImportOrderFiles(int fileId)
        {
            return _context.ImportOrderFile
                .Where(o => o.FILE_ID == fileId)
                .ToList();
        }

        public List<ImportTaxFile> GetImportTaxFiles(int fileId)
        {
            return _context.ImportTaxFile
                .Where(t => t.FILE_ID == fileId)
                .ToList();
        }

    }
}
