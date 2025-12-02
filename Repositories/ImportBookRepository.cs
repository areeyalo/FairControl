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
    public class ImportBookRepository : IImportBookRepository
    {
        private readonly fairdatabaseContext _context;
        private readonly ILogger<ImportBookRepository> _logger;
        private readonly IMasterDataServices _masterDataServices;

        public ImportBookRepository(fairdatabaseContext context, IMasterDataServices masterDataServices, ILogger<ImportBookRepository> logger)
        {
            _context = context;
            _masterDataServices = masterDataServices;
            _logger = logger;
        }


        public async Task<List<FairDataDTO>> GetFairDataAsync()
        {
            return await _context.FairData
                .Where(f => f.FAIR_STATUS != "D")
                .OrderByDescending(f => f.FAIR_END_DATE)
                .Select(f => new FairDataDTO
                {
                    FAIR_ID = f.FAIR_ID,
                    FAIR_DESC = f.FAIR_DESC,
                    FAIR_START_DATE = f.FAIR_START_DATE,
                    FAIR_END_DATE = f.FAIR_END_DATE
                })
                .ToListAsync();
        }

        public async Task<List<FairData>> GetFairsAsync(DateTime startDate, DateTime endDate)
        {
            return await _context.FairData
                .Where(f => f.FAIR_START_DATE <= endDate  && f.FAIR_END_DATE >= startDate && f.FAIR_STATUS != "D")
                .OrderByDescending(f => f.FAIR_ID)
                .ToListAsync();
        }
        public async Task<List<FairData>> GetFairsByIdAsync(int fairId)
        {
            return await _context.FairData
                .Where(f => f.FAIR_ID == fairId && f.FAIR_STATUS != "D")
                .OrderByDescending(f => f.FAIR_ID)
                .ToListAsync();
        }


        public async Task<string> GetFairHeadTypeAsync(int fairId)
     => await _context.FairData
         .Where(f => f.FAIR_ID == fairId)
         .Select(f => f.FAIR_HEAD_TYPE)
         .FirstOrDefaultAsync();

        public async Task<string> GetCustomerIdAsync(int fairId)
            => await _context.FairData
                .Where(f => f.FAIR_ID == fairId)
                .Select(f => f.CUSTID)
                .FirstOrDefaultAsync();

        public async Task<string> GetFairStatementCodeAsync(int fairId)
            => await _context.FairData
                .Where(f => f.FAIR_ID == fairId)
                .Select(f => f.FAIR_STATEMENT_CODE)
                .FirstOrDefaultAsync();

        public async Task<string> GetCreatedByAsync()
            => await _context.ImportFiles
                .Select(f => f.CREATED_BY)
                .Union(_context.UploadsFile.Select(u => u.CREATED_BY))
                .FirstOrDefaultAsync();

        public async Task<bool> IsFileExistingAsync(string fileName)
        {
            return await _context.UploadsFile.AnyAsync(f => f.FILE_NAME == fileName && f.FLAG_DEL == "0") ||
                   await _context.ImportFiles.AnyAsync(f => f.FILE_NAME == fileName && f.FLAG_DEL == "0");
        }

        public async Task AddImportFilesAsync(List<ImportFile> files)
        {
            await _context.ImportFiles.AddRangeAsync(files);
            await _context.SaveChangesAsync();
        }

        public async Task<List<ImportFile>> GetFilesToProcessAsync(int fairId)
        {
            return await _context.ImportFiles
                .Where(f => f.FAIR_ID == fairId && f.FILE_STATUS == "U")
                .ToListAsync();
        }

        public async Task<Dictionary<string, int>> GetFileDictionaryAsync(List<ImportFile> importedFiles)
        {

            return importedFiles.ToDictionary(f => f.FILE_NAME, f => f.FILE_ID);
        }


        public async Task<List<ImportTempTotalFile>> AddTempTotalFilesAsync(List<ImportTempTotalFile> files)
        {
            await _context.ImportTempTotalFile.AddRangeAsync(files);
            await _context.SaveChangesAsync();
            return files;
        }

        public async Task<List<ImportTempOrderFile>> AddTempOrderFilesAsync(List<ImportTempOrderFile> files)
        {
            await _context.ImportTempOrderFile.AddRangeAsync(files);
            await _context.SaveChangesAsync();
            return files;
        }

        public async Task<List<ImportTempTaxFile>> AddTempTaxFilesAsync(List<ImportTempTaxFile> files)
        {
            await _context.ImportTempTaxFile.AddRangeAsync(files);
            await _context.SaveChangesAsync();
            return files;
        }

    }
}
