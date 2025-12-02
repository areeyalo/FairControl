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
using Microsoft.EntityFrameworkCore.Storage;

namespace FairControlManagement.Repositories
{
    public class ImportRepository : IImportRepository
    {
        private readonly fairdatabaseContext _context;
        private readonly IMasterDataServices _masterDataServices;

        public ImportRepository(fairdatabaseContext context, IMasterDataServices masterDataServices)
        {
            _context = context;
            _masterDataServices = masterDataServices;

        }

        public List<SelectListItem> GetFairList(DateTime startDate, DateTime endDate)
        {
            return _context.FairData
                .Where(f => f.FAIR_STATUS != "D" &&
                            f.FAIR_START_DATE <= endDate &&
                            f.FAIR_END_DATE >= startDate)
               .OrderByDescending(f => f.FAIR_ID)
                .Select(f => new SelectListItem
                {
                    Value = f.FAIR_ID.ToString(),
                    Text = $"{f.FAIR_ID} - {f.FAIR_DESC} - ({f.FAIR_START_DATE:dd/MM/yyyy} - {f.FAIR_END_DATE:dd/MM/yyyy})"
                })
                .ToList();
        }

        public List<SelectListItem> SearchFairList(DateTime? startDate, DateTime? endDate)
        {
            return _context.FairData
                .AsNoTracking()
                .Where(f => f.FAIR_STATUS != "D" &&
                            (startDate == null || f.FAIR_END_DATE >= startDate) &&
                            (endDate == null || f.FAIR_START_DATE <= endDate))
               .OrderByDescending(f => f.FAIR_ID)
                .Select(f => new SelectListItem
                {
                    Value = f.FAIR_ID.ToString(),
                    Text = $"{f.FAIR_ID} - {f.FAIR_DESC} - ({f.FAIR_START_DATE:dd/MM/yyyy} - {f.FAIR_END_DATE:dd/MM/yyyy})"
                })
                .ToList();
        }

        public string GetFairHeadType(int fairId)
        {
            return _context.FairData
                .Where(f => f.FAIR_ID == fairId)
                .Select(f => f.FAIR_HEAD_TYPE)
                .FirstOrDefault();
        }

        public int GetTotalBookNo() =>
      _context.ImportFiles
      .Where(f => f.FLAG_DEL == "0")
      .Select(f => f.BOOK_NO.Trim().ToLower())
      .Distinct()
      .Count();

        public int GetTotalFiles() =>
            _context.ImportFiles.Count(f => f.FLAG_DEL == "0");

        public int GetTotalSuccess() =>
            _context.ImportFiles.Count(f => f.FLAG_DEL == "0" && f.FILE_STATUS == "P");

        public int GetTotalError() =>
            _context.ImportFiles.Count(f => f.FLAG_DEL == "0" && f.FILE_STATUS == "E");

        public List<ImportTempTotalFile> GetTempTotal() =>
       _context.ImportTempTotalFile.Where(t => t.FLAG_DEL == "0" && t.BILL_STATUS != "cancelled").ToList();

        public List<ImportTempOrderFile> GetTempOrder() =>
            _context.ImportTempOrderFile.Where(o => o.FLAG_DEL == "0" && o.BILL_STATUS != "cancelled").ToList();

        public List<ImportTempTaxFile> GetTempTax() =>
            _context.ImportTempTaxFile.Where(t => t.FLAG_DEL == "0").ToList();

        public List<UsersName> GetEmployees() =>
            _context.UsersName.Where(e => e.FLAG_DEL == "0").ToList();

        public List<ImportFile> GetImportFiles() =>
            _context.ImportFiles.Where(f => f.FLAG_DEL == "0").ToList();

        public void UpdateImportFile(ImportFile file)
        {
            _context.ImportFiles.Update(file);
        }

        public void SaveChanges()
        {
            _context.SaveChanges();
        }
        public List<FairData> GetFairListDate(DateTime startDate, DateTime endDate)
        {
            return _context.FairData
                .Where(f => f.FAIR_START_DATE <= endDate && f.FAIR_END_DATE >= startDate)
                .OrderByDescending(f => f.FAIR_ID)
                .ToList();
        }

        public IDbContextTransaction BeginTransaction()
        {
            return _context.Database.BeginTransaction();
        }

        public void DeleteTempFiles(string bookNo)
        {
            _context.Database.ExecuteSqlRaw("DELETE FROM FCM_TEMP_FILES WHERE BOOK_NO = {0} AND FILE_STATUS = 'E' AND FLAG_DEL != '1'", bookNo);
        }

        public void DeleteTempTotalFiles(string bookNo)
        {
            _context.Database.ExecuteSqlRaw("DELETE FROM FCM_TEMP_TOTAL_FILES WHERE BOOK_NO = {0} AND FLAG_DEL != '1'", bookNo);
        }

        public void DeleteTempOrderFiles(string bookNo)
        {
            _context.Database.ExecuteSqlRaw("DELETE FROM FCM_TEMP_ORDER_FILES WHERE BOOK_NO = {0} AND FLAG_DEL != '1'", bookNo);
        }

        public void DeleteTempTaxFiles(string bookNo)
        {
            _context.Database.ExecuteSqlRaw("DELETE FROM FCM_TEMP_TAX_FILES WHERE BOOK_NO = {0} AND FLAG_DEL != '1'", bookNo);
        }
    }
}
