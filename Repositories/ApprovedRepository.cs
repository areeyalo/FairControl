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
    public class ApprovedRepository : IApprovedRepository
    {
        private readonly fairdatabaseContext _context;
        private readonly ILogger<ApprovedRepository> _logger;
        private readonly IMasterDataServices _masterDataServices;

        public ApprovedRepository(fairdatabaseContext context, IMasterDataServices masterDataServices, ILogger<ApprovedRepository> logger)
        {
            _context = context;
            _masterDataServices = masterDataServices;
            _logger = logger;
        }
        public async Task<List<SelectListItem>> GetFairsAsync(DateTime startDate, DateTime endDate)
        {
            var fairs = await _context.FairData
                .Where(f => f.FAIR_START_DATE <= endDate && f.FAIR_END_DATE >= startDate)
                .Join(
                    _context.UploadsFile.Where(u => u.FLAG_DEL == "0" && u.STEP_ID == 10),
                    fair => fair.FAIR_ID,
                    upload => upload.FAIR_ID,
                    (fair, upload) => fair
                )
                .Distinct()
                .OrderByDescending(f => f.FAIR_ID)
                .Select(f => new SelectListItem
                {
                    Value = f.FAIR_ID.ToString(),
                    Text = $"{f.FAIR_ID} - {f.FAIR_DESC} - ({f.FAIR_START_DATE:dd/MM/yyyy} - {f.FAIR_END_DATE:dd/MM/yyyy})"
                })
                .ToListAsync();

            return fairs;
        }

        public async Task<List<SelectListItem>> SearchFairsAsync(DateTime? startDate, DateTime? endDate, string fairDesc)
        {
            var query = from uploadFile in _context.UploadsFile
                        join fair in _context.FairData
                            on uploadFile.FAIR_ID equals fair.FAIR_ID
                        where uploadFile.FLAG_DEL == "0" && uploadFile.STEP_ID == 10
                        select new
                        {
                            fair.FAIR_ID,
                            fair.FAIR_DESC,
                            fair.FAIR_START_DATE,
                            fair.FAIR_END_DATE
                        };

            if (startDate.HasValue)
                query = query.Where(f => f.FAIR_END_DATE >= startDate.Value);
            if (endDate.HasValue)
                query = query.Where(f => f.FAIR_START_DATE <= endDate.Value);
            if (!string.IsNullOrEmpty(fairDesc))
                query = query.Where(f => f.FAIR_DESC.Contains(fairDesc));

            var fairList = await query.ToListAsync();

            var fairs = fairList
                .GroupBy(f => f.FAIR_ID)
                .Select(g => g.First())
                .OrderByDescending(f => f.FAIR_ID)
                .Select(f => new SelectListItem
                {
                    Value = f.FAIR_ID.ToString(),
                    Text = $"{f.FAIR_ID} - {f.FAIR_DESC} - ({f.FAIR_START_DATE:dd/MM/yyyy} - {f.FAIR_END_DATE:dd/MM/yyyy})"
                })
                .ToList();

            return fairs;
        }

        public async Task<List<UploadsFile>> GetUploadsFileAsync(int fairId, int stepId = 10)
        {
            return await _context.UploadsFile
                .Where(f => f.FLAG_DEL == "0" && f.FAIR_ID == fairId && f.STEP_ID == stepId)
                .ToListAsync();
        }

        public async Task<FairData?> GetFairAsync(int fairId)
        {
            return await _context.FairData
                .Where(f => f.FAIR_ID == fairId)
                .FirstOrDefaultAsync();
        }

        public async Task<List<UsersName>> GetActiveEmployeesAsync()
        {
            return await _context.UsersName
                .Where(e => e.FLAG_DEL == "0")
                .ToListAsync();
        }

        public async Task<List<ImportTotalFile>> GetImportTotalFilesAsync()
        {
            return await _context.ImportTotalFile
                .Where(t => t.FLAG_DEL == "0" && t.BILL_STATUS != "cancelled")
                .ToListAsync();
        }

        public async Task<Dictionary<(int FairId, string BookId), ReportBookHeaderDTO>> GetReportBookHeaderDictAsync()
        {
            var list = await _context.ReportBookHeader
               .Where(r => !r.FLAG_DEL)
                .Select(r => new ReportBookHeaderDTO
                {
                    FAIR_ID = r.FAIR_ID,
                    BOOK_ID = r.BOOK_ID,
                    NET_QUANTITY = r.NET_QUANTITY,
                    NET_AMOUNT = r.NET_AMOUNT,
                    TAX_TOTAL_BILL = r.TAX_TOTAL_BILL,
                    TAX_TOTAL_QTY = r.TAX_TOTAL_QTY,
                    TAX_TOTAL_AMOUNT = r.TAX_TOTAL_AMOUNT,
                    BILL_END = r.BILL_END,
                    CANCEL_BILL_COUNT = r.CANCEL_BILL_COUNT,
                    TAX_TOTAL_VAT = r.TAX_TOTAL_VAT
                })
                .ToListAsync();

            return list
                .GroupBy(r => new { r.FAIR_ID, r.BOOK_ID })
                .ToDictionary(g => (g.Key.FAIR_ID, g.Key.BOOK_ID), g => g.First());
        }

        public async Task<Dictionary<string, decimal>> GetOrderItemSummaryAsync()
        {
            return await (from uf in _context.UploadsFile
                          join o in _context.ImportOrderFile on uf.FILE_ID equals o.FILE_ID
                          join ot in _context.ImportOrderItem on o.ORD_DETAIL_ID equals ot.ORD_DETAIL_ID
                          where uf.FLAG_DEL == "0" && o.FLAG_DEL == "0"
                          group ot by uf.BOOK_NO into g
                          select new
                          {
                              BOOK_NO = g.Key,
                              SUM_NEW_NET_PRICE_EXCVAT = g.Sum(x => (decimal?)x.NEW_NET_PRICE_EXCVAT) ?? 0
                          })
                          .ToDictionaryAsync(
                              x => x.BOOK_NO,
                              x => x.SUM_NEW_NET_PRICE_EXCVAT
                          );
        }

        public async Task ApproveBooksAsync(IEnumerable<string> bookIds, IEnumerable<string> incorrectBookIds, string approvedNote, string empId)
        {
            var incorrectSet = incorrectBookIds?.ToHashSet() ?? new HashSet<string>();

            foreach (var bookId in bookIds)
            {
                var filesToUpdate = _context.UploadsFile
                    .Where(f => f.BOOK_NO == bookId &&  f.FLAG_DEL != "1")
                    .ToList();

                foreach (var file in filesToUpdate)
                {
                    file.STEP_ID = 20;
                    file.APPROVED_BY = empId;
                    file.APPROVED_ON = DateTime.Now;

                    if (incorrectSet.Contains(file.BOOK_NO) && !string.IsNullOrEmpty(approvedNote))
                    {
                        file.APPROVED_RESULT = approvedNote.Trim();
                    }
                }
            }

            await _context.SaveChangesAsync();
        }

        public async Task RejectBooksAsync(IEnumerable<string> bookIds, string rejectNote, string empId)
        {
            foreach (var bookId in bookIds)
            {
                var filesToUpdate = _context.UploadsFile.Where(f => f.BOOK_NO == bookId && f.FLAG_DEL == "0").ToList();

                foreach (var file in filesToUpdate)
                {
                    file.STEP_ID = 30;
                    file.FLAG_DEL = "1";
                    file.REJECTED_BY = empId;
                    file.REJECTED_ON = DateTime.Now;
                    file.REJECTED_RESULT = rejectNote;

                    _context.ImportTotalFile.Where(t => t.FILE_ID == file.FILE_ID).ToList().ForEach(t => t.FLAG_DEL = "1");
                    _context.ImportOrderFile.Where(o => o.FILE_ID == file.FILE_ID).ToList().ForEach(o => o.FLAG_DEL = "1");

                    var orderItemIds = _context.ImportOrderFile.Where(o => o.FILE_ID == file.FILE_ID)
                                            .Select(o => o.ORD_DETAIL_ID)
                                            .ToList();
                    foreach (var ordId in orderItemIds)
                        _context.ImportOrderItem.Where(i => i.ORD_DETAIL_ID == ordId).ToList().ForEach(i => i.FLAG_DEL = "1");

                    _context.ImportTaxFile.Where(t => t.FILE_ID == file.FILE_ID).ToList().ForEach(t => t.FLAG_DEL = "1");
                }
            }

            await _context.SaveChangesAsync();
        }

        public async Task<UploadFairData> GetFileDetailAsync(int fileId, string fileType)
        {
            var file = await _context.UploadsFile
                .FirstOrDefaultAsync(f => f.FILE_ID == fileId && f.FLAG_DEL == "0");

            if (file == null)
                return null;

            var bookId = file.BOOK_NO;

            var model = new UploadFairData
            {
                CurrentFileType = fileType.ToUpper()
            };

            switch (fileType.ToUpper())
            {
                case "TOTAL":
                    model.ImportTotalFile = await _context.ImportTotalFile
                        .Join(_context.UploadsFile,
                            total => total.FILE_ID,
                            uf => uf.FILE_ID,
                            (total, uf) => new { total, uf })
                        .Where(x => x.uf.BOOK_NO == bookId && x.uf.FLAG_DEL == "0")
                        .Select(x => x.total)
                        .ToListAsync();
                    break;

                case "ORDER":
                    model.ImportOrderFile = await _context.ImportOrderFile
                        .Join(_context.UploadsFile,
                            order => order.FILE_ID,
                            uf => uf.FILE_ID,
                            (order, uf) => new { order, uf })
                        .Where(x => x.uf.BOOK_NO == bookId && x.uf.FLAG_DEL == "0")
                        .Select(x => x.order)
                        .ToListAsync();
                    break;

                case "TAX":
                    model.ImportTaxFile = await _context.ImportTaxFile
                        .Join(_context.UploadsFile,
                            tax => tax.FILE_ID,
                            uf => uf.FILE_ID,
                            (tax, uf) => new { tax, uf })
                        .Where(x => x.uf.BOOK_NO == bookId && x.uf.FLAG_DEL == "0")
                        .Select(x => x.tax)
                        .ToListAsync();
                    break;
            }

            return model;
        }
    }
}
