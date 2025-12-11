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
    public class DownloadRepository : IDownloadRepository
    {
        private readonly fairdatabaseContext _context;
        private readonly IMasterDataServices _masterDataServices;

        public DownloadRepository(fairdatabaseContext context, IMasterDataServices masterDataServices)
        {
            _context = context;
            _masterDataServices = masterDataServices;

        }
        public List<FairStatementDownload> GetFairData(DateTime startDate, DateTime endDate)
        {
            return _context.UploadsFile
                .Where(f => f.FLAG_DEL == "0" &&
                            f.BILL_DATE >= startDate &&
                            f.BILL_DATE <= endDate)
                .Select(f => new FairStatementDownload
                {
                    FAIR_STATEMENT_CODE = f.FAIR_STATEMENT_CODE,
                    BILL_DATE = f.BILL_DATE
                })
                .ToList();
        }

        public List<FairStatementDownload> GetFairData(DateTime? startDate, DateTime? endDate)
        {
            var query = _context.UploadsFile
                .Where(f => f.FLAG_DEL == "0")
                .Select(f => new FairStatementDownload
                {
                    FAIR_STATEMENT_CODE = f.FAIR_STATEMENT_CODE,
                    BILL_DATE = f.BILL_DATE
                });

            if (startDate.HasValue)
                query = query.Where(f => f.BILL_DATE >= startDate.Value);

            if (endDate.HasValue)
                query = query.Where(f => f.BILL_DATE <= endDate.Value);

            return query.ToList();
        }

        public List<Logs> GetDownloadLogs()
        {
            return _context.Logs
                .Where(l => l.LOG_ACTION == "DOWNLOAD"
                         && l.LOG_DETAIL.Contains("DOWNLOAD FAIR ID :"))
                .ToList();
        }

        public Dictionary<string, (string Name, string Surname)> GetUsersLookup()
        {
            return _context.UsersName
                .Select(u => new
                {
                    u.EMP_ID,
                    u.EMP_NAME,
                    u.EMP_SURNAME
                })
                .ToList() 
                .ToDictionary(
                    x => x.EMP_ID,
                    x => (x.EMP_NAME, x.EMP_SURNAME)
                );
        }

        public HtmlDocument LoadHtmlTable(string html)
        {
            var doc = new HtmlAgilityPack.HtmlDocument();
            doc.LoadHtml(html);
            return doc;
        }
    }
}
