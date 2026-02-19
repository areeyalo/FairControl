using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DocumentFormat.OpenXml.Bibliography;
using DocumentFormat.OpenXml.Spreadsheet;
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

        public Dictionary<int, SummaryResultDTO> GetSummaryByFairDate(DateTime startDate, DateTime endDate)
        {
            string summarySql = @"
        SELECT 
            uf.FILE_ID, 
            SUM(ot.QTY) as SUM_QTY, 
            SUM(ot.NET_PRICE_INCVAT) as SUM_NETPRICE_INCVAT,
            SUM(ot.NEW_VAT_AMT) as SUM_NEW_VAT_AMT,
            SUM(ot.NEW_NET_PRICE_EXCVAT) as SUM_NEW_NET_PRICE_EXCVAT,
            COUNT(DISTINCT ot.BILL_NO) as TOTAL_BILL
        FROM FCM_FILES uf
        JOIN FCM_ORDER_DETAIL o ON uf.FILE_ID = o.FILE_ID
        JOIN FCM_ORDER_DETAIL_ITEM ot ON o.ORD_DETAIL_ID = ot.ORD_DETAIL_ID
        JOIN FAIR fair ON uf.FAIR_ID = fair.FAIR_ID
        WHERE uf.FILE_STATUS != 'E' 
          AND fair.FAIR_START_DATE <= {1}
          AND fair.FAIR_END_DATE >= {0}
        GROUP BY uf.FILE_ID";

            return _context.Database
                .SqlQueryRaw<SummaryResultDTO>(summarySql, startDate, endDate)
                .ToDictionary(x => x.FILE_ID, x => x);
        }

        public List<TableTrackStatusDTO> GetUploadsByFairDate(DateTime startDate, DateTime endDate)
        {
            string uploadsSql = @"
                   SELECT 
                uf.*, 
                f.FAIR_DESC,
                c.EMP_NAME AS CREATED_NAME, c.EMP_SURNAME AS CREATED_SURNAME,
                a.EMP_NAME AS APPROVED_NAME, a.EMP_SURNAME AS APPROVED_SURNAME,
                r.EMP_NAME AS REJECTED_NAME, r.EMP_SURNAME AS REJECTED_SURNAME,
                bh.FIRST_BILL,
                bh.LAST_BILL
            FROM FCM_FILES uf
            LEFT JOIN FAIR f ON uf.FAIR_ID = f.FAIR_ID
            LEFT JOIN MASTER_USERNAME c ON uf.CREATED_BY = c.EMP_ID
            LEFT JOIN MASTER_USERNAME a ON uf.APPROVED_BY = a.EMP_ID
            LEFT JOIN MASTER_USERNAME r ON uf.REJECTED_BY = r.EMP_ID
            LEFT JOIN (
                SELECT 
                    FILE_ID,
                    CAST(MIN(CAST(BILL_NO AS INT)) AS NVARCHAR) AS FIRST_BILL, 
                    CAST(MAX(CAST(BILL_NO AS INT)) AS NVARCHAR) AS LAST_BILL
                FROM FCM_ORDER_HEAD
                GROUP BY FILE_ID
            ) bh ON uf.FILE_ID = bh.FILE_ID
            WHERE uf.FILE_STATUS != 'E' 
              AND uf.FAIR_ID IS NOT NULL
              AND f.FAIR_START_DATE <= {1}
              AND f.FAIR_END_DATE >= {0}";

            return _context.Database
                .SqlQueryRaw<TableTrackStatusDTO>(uploadsSql, startDate, endDate)
                .ToList();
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

        public Dictionary<int, SummaryResultDTO> GetOrderItemSummary(List<int> fairIds)
        {
            var validIds = fairIds ?? new List<int>();
            string fairIdList = validIds.Any() ? string.Join(",", validIds) : "0";

            string summarySql = $@"
            SELECT 
                uf.FILE_ID, 
                SUM(ot.QTY) as SUM_QTY, 
                SUM(ot.NET_PRICE_INCVAT) as SUM_NETPRICE_INCVAT,
                SUM(ot.NEW_VAT_AMT) as SUM_NEW_VAT_AMT,
                SUM(ot.NEW_NET_PRICE_EXCVAT) as SUM_NEW_NET_PRICE_EXCVAT,
                COUNT(DISTINCT ot.BILL_NO) as TOTAL_BILL
            FROM FCM_FILES uf
            JOIN FCM_ORDER_DETAIL o ON uf.FILE_ID = o.FILE_ID
            JOIN FCM_ORDER_DETAIL_ITEM ot ON o.ORD_DETAIL_ID = ot.ORD_DETAIL_ID
            WHERE uf.FILE_STATUS != 'E'
              AND uf.FAIR_ID IN ({fairIdList})
            GROUP BY uf.FILE_ID";

            return _context.Database
                .SqlQueryRaw<SummaryResultDTO>(summarySql)
                .ToDictionary(x => x.FILE_ID, x => x);
        }


        public List<TableTrackStatusDTO> GetUploads(List<int> fairIds)
        {
            var validIds = fairIds ?? new List<int>();
            string fairIdList = validIds.Any() ? string.Join(",", validIds) : "0";

            string uploadsSql = $@"
             SELECT 
                 uf.*, 
                 f.FAIR_DESC,
                 c.EMP_NAME AS CREATED_NAME, c.EMP_SURNAME AS CREATED_SURNAME,
                 a.EMP_NAME AS APPROVED_NAME, a.EMP_SURNAME AS APPROVED_SURNAME,
                 r.EMP_NAME AS REJECTED_NAME, r.EMP_SURNAME AS REJECTED_SURNAME,
	             bh.FIRST_BILL,
                 bh.LAST_BILL
             FROM FCM_FILES uf
             LEFT JOIN FAIR f ON uf.FAIR_ID = f.FAIR_ID
             LEFT JOIN MASTER_USERNAME c ON uf.CREATED_BY = c.EMP_ID
             LEFT JOIN MASTER_USERNAME a ON uf.APPROVED_BY = a.EMP_ID
             LEFT JOIN MASTER_USERNAME r ON uf.REJECTED_BY = r.EMP_ID
             LEFT JOIN (
                SELECT 
                    FILE_ID,
                    CAST(MIN(CAST(BILL_NO AS INT)) AS NVARCHAR) AS FIRST_BILL, 
                    CAST(MAX(CAST(BILL_NO AS INT)) AS NVARCHAR) AS LAST_BILL
                FROM FCM_ORDER_HEAD
                GROUP BY FILE_ID
            ) bh ON uf.FILE_ID = bh.FILE_ID
             WHERE uf.FILE_STATUS != 'E'
              AND uf.FAIR_ID IN ({fairIdList});";

            return _context.Database
                .SqlQueryRaw<TableTrackStatusDTO>(uploadsSql)
                .ToList();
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

        public async Task<List<UploadsFile>> GetUploadsFilesByMultipleFairsAsync(
     List<int> fairIds,
     DateTime? startF,
     DateTime? endF,
     DateTime? startB,
     DateTime? endB,
     string fairDesc)
        {
            string sql = "SELECT * FROM FCM_FILES WHERE 1=1";

            if (startB.HasValue)
                sql += $" AND BILL_DATE >= '{startB.Value:yyyy-MM-dd} 00:00:00'";
            if (endB.HasValue)
                sql += $" AND BILL_DATE <= '{endB.Value:yyyy-MM-dd} 23:59:59'";
  
            var files = await _context.UploadsFile
                .FromSqlRaw(sql)
                .AsNoTracking()
                .ToListAsync();

            var fairQuery = _context.FairData.AsNoTracking().AsQueryable();

            bool isFairFiltering = startF.HasValue || endF.HasValue || !string.IsNullOrEmpty(fairDesc);

            if (startF.HasValue) fairQuery = fairQuery.Where(f => f.FAIR_END_DATE >= startF.Value);
            if (endF.HasValue) fairQuery = fairQuery.Where(f => f.FAIR_START_DATE <= endF.Value);
            if (!string.IsNullOrEmpty(fairDesc)) fairQuery = fairQuery.Where(f => f.FAIR_DESC.Contains(fairDesc));

            var fairDict = await fairQuery.ToDictionaryAsync(x => x.FAIR_ID);


            var result = new List<UploadsFile>();

            foreach (var file in files)
            {
   
                FairData fairInfo = null;


                bool hasFairInfo = file.FAIR_ID.HasValue && fairDict.TryGetValue(file.FAIR_ID.Value, out fairInfo);

                if (hasFairInfo)
                {
                    file.FairData = fairInfo;
                }

                if (isFairFiltering && !hasFairInfo) continue;

                if (fairIds != null && fairIds.Any())
                {
                    if (file.FAIR_ID.HasValue && fairIds.Contains(file.FAIR_ID.Value))
                    {
                        result.Add(file);
                    }
                }
                else
                {
            
                    result.Add(file);
                }
            }

            return result.OrderBy(f => f.BILL_DATE).ToList();
        }

        public async Task<List<UsersName>> GetActiveEmployeesAsync()
        {
            return await _context.UsersName
                .ToListAsync();
        }

        public async Task<Dictionary<int, decimal>> GetOrderItemSummaryAsync()
        {
            
            var summary = await _context.Database.SqlQueryRaw<SummaryNewNetPriceDTO>(@"
        SELECT 
            uf.FILE_ID, 
            SUM(CAST(ISNULL(ot.NEW_NET_PRICE_EXCVAT, 0) AS DECIMAL(18,2))) AS SUM_NEW_NET_PRICE_EXCVAT
        FROM FCM_FILES uf
        INNER JOIN FCM_ORDER_DETAIL o ON uf.FILE_ID = o.FILE_ID
        INNER JOIN FCM_ORDER_DETAIL_ITEM ot ON o.ORD_DETAIL_ID = ot.ORD_DETAIL_ID
        GROUP BY uf.FILE_ID")
                .ToListAsync();

            return summary.ToDictionary(x => x.FILE_ID, x => x.SUM_NEW_NET_PRICE_EXCVAT);
        }

        public async Task<List<ImportTotalFile>> GetImportTotalFilesAsync()
        {
            return await _context.ImportTotalFile
                .Where(t => t.BILL_STATUS != "cancelled")
                .ToListAsync();
        }
    }
}
