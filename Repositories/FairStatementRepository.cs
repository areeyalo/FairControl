using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using FairControlManagement.Controllers;
using FairControlManagement.Data;
using FairControlManagement.DTO;
using FairControlManagement.Interfaces;
using FairControlManagement.Models;
using HtmlAgilityPack;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace FairControlManagement.Repositories
{
    public class FairStatementRepository : IFairStatementRepository
    {
        private readonly fairdatabaseContext _context;
        private readonly IMasterDataServices _masterDataServices;
        private readonly fairexpensedatabaseContext _dbcontext;

        public FairStatementRepository(fairdatabaseContext context, IMasterDataServices masterDataServices, fairexpensedatabaseContext dbcontext)
        {
            _context = context;
            _masterDataServices = masterDataServices;
            _dbcontext = dbcontext;
        }

        public List<(string FAIR_STATEMENT_CODE, DateTime? BILL_DATE)>
        GetFairDataWithDates(DateTime start, DateTime end)
        {
            return (from upload in _context.UploadsFile
                    join fair in _context.FairData
                    on upload.FAIR_ID equals fair.FAIR_ID
                    where upload.FLAG_DEL == "0"
                          && upload.BILL_DATE.HasValue
                          && upload.BILL_DATE.Value.Date >= start.Date
                          && upload.BILL_DATE.Value.Date <= end.Date
                    select new ValueTuple<string, DateTime?>(
                        fair.FAIR_STATEMENT_CODE,
                        upload.BILL_DATE
                    ))
                    .ToList();
        }


        public Dictionary<string, string> GetCustomerDict()
        {
            return _dbcontext.MasCust
                 .Where(c => c.FLAG_STATUS == "A")
                .ToDictionary(
                    x => x.CUST_ID?.Trim(),    
                    x => x.CUST_NAME?.Trim() ?? x.CUST_ID
                );
        }


        public Dictionary<string, string> GetStatementDict()
      => _dbcontext.MasFair
          .ToDictionary(x => x.FAIR_CODE.Trim().ToLower(), x => x.FAIR_NAME ?? x.FAIR_CODE);


        public Dictionary<int, string> GetFairDescByStatementCode(string statementCode)
            => _context.FairData
                .Where(f => f.FAIR_STATEMENT_CODE == statementCode)
                .ToDictionary(f => f.FAIR_ID, f => f.FAIR_DESC);


        public List<(UploadsFile upload, DateTime BILL_DATE)>
            GetFairDataTable(string statementCode, DateTime start, DateTime end)
        {
            return (from upload in _context.UploadsFile
                    join import in _context.ImportTotalFile
                    on upload.FILE_ID equals import.FILE_ID
                    where upload.FLAG_DEL == "0"
                          && upload.FAIR_STATEMENT_CODE == statementCode
                          && import.BILL_DATE.HasValue
                          && import.BILL_DATE.Value.Date >= start.Date
                          && import.BILL_DATE.Value.Date <= end.Date
                    select new ValueTuple<UploadsFile, DateTime>(
                        upload,
                        import.BILL_DATE.Value
                    ))
                    .ToList();
        }


        public Dictionary<string, (string Name, string Surname)> GetUsersLookup()
        {
            return _context.UsersName
                .ToDictionary(
                    x => x.EMP_ID,
                    x => (x.EMP_NAME, x.EMP_SURNAME)
                );
        }

        public List<Logs> GetDownloadLogs()
        {
            return _context.Logs
                .Where(l => l.LOG_ACTION == "DOWNLOAD"
                        && l.LOG_DETAIL.Contains("DOWNLOAD FAIR ID :"))
                .ToList();
        }
    }
}
