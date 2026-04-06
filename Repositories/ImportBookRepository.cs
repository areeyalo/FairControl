using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using FairControlManagement.Controllers;
using FairControlManagement.Data;
using FairControlManagement.DTO;
using FairControlManagement.Interfaces;
using FairControlManagement.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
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

        public async Task<string> GetUploaderByFileNameAsync(string fileName)
        {
         
            var uploader = await _context.ImportFiles
                .Where(f => f.FILE_NAME == fileName)
                .Select(f => f.CREATED_BY)
                .FirstOrDefaultAsync();

            if (uploader == null)
            {
                uploader = await _context.UploadsFile
                    .Where(u => u.FILE_NAME == fileName)
                    .Select(u => u.CREATED_BY)
                    .FirstOrDefaultAsync();
            }

            return uploader ?? "unknow";
        }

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
            //await _context.SaveChangesAsync();
            return files;
        }

        public async Task<List<ImportTempOrderFile>> AddTempOrderFilesAsync(List<ImportTempOrderFile> files)
        {
            await _context.ImportTempOrderFile.AddRangeAsync(files);
            //await _context.SaveChangesAsync();
            return files;
        }

        public async Task<List<ImportTempTaxFile>> AddTempTaxFilesAsync(List<ImportTempTaxFile> files)
        {
            await _context.ImportTempTaxFile.AddRangeAsync(files);
            //await _context.SaveChangesAsync();
            return files;
        }

        public async Task<List<FairBookDTO>> GetValidBooksByFairIdAsync(int fairId)
        {
            var result = new List<FairBookDTO>();
            var connection = _context.Database.GetDbConnection();

            try
            {
                if (connection.State != ConnectionState.Open)
                    await connection.OpenAsync();

                using (var command = connection.CreateCommand())
                {

                    command.CommandText = @"
                SELECT DISTINCT f.FAIR_ID, fc.ACTIVEDATE, fb.BOOK_ID, fc.COM_TYPE_ID
                FROM FAIR as f 
                INNER JOIN FAIR_COM AS fc ON f.FAIR_ID = fc.FAIR_ID 
                INNER JOIN FAIR_BOOK AS fb ON fc.FAIR_COM_ID = fb.FAIR_COM_ID 
                    AND f.MONITOR_ID = fb.MONITOR_ID 
                WHERE f.FAIR_STATUS != 'D' AND f.FAIR_ID = @fairId";

   
                    var param = command.CreateParameter();
                    param.ParameterName = "@fairId";
                    param.Value = fairId;
                    command.Parameters.Add(param);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            result.Add(new FairBookDTO
                            {
                                FAIR_ID = reader.IsDBNull(0) ? null : reader.GetInt32(0),
                                ACTIVEDATE = reader.IsDBNull(1) ? null : reader.GetDateTime(1),
                                BOOK_ID = reader.IsDBNull(2) ? null : reader.GetInt32(2),
                                COM_TYPE_ID = reader.IsDBNull(3) ? null : reader.GetInt32(3)
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SQL Error in GetValidBooksByFairIdAsync");
                throw;
            }

            finally
            {
                if (connection.State == ConnectionState.Open)
                    await connection.CloseAsync();
            }

            return result;
        }
    }
}
