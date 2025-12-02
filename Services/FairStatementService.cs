using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using FairControlManagement.DTO;
using FairControlManagement.Interfaces;
using FairControlManagement.Models;
using FairControlManagement.Repositories;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;

namespace FairControlManagement.Services
{
    public class FairStatementServices : IFairStatementServices
    {
        private readonly IFairStatementRepository _fairstatementRepository;
        private readonly IMasterDataServices _masterDataServices;
        private readonly IWebHostEnvironment _env;
        private readonly fairdatabaseContext _context;
        private readonly IDownloadServices _downloadServices;

        public FairStatementServices(IFairStatementRepository repository, IMasterDataServices masterDataServices,IWebHostEnvironment env, fairdatabaseContext context, IDownloadServices downloadServices)
        {
            _fairstatementRepository = repository;
            _masterDataServices = masterDataServices;
            _env = env;
            _context = context;
            _downloadServices = downloadServices;
        }

        public UploadFairData GetFairStatementData(int fairId,string statementCode,string startDate,string endDate)
        {
            DateTime start = ParseDate(startDate, DateTime.Now.AddDays(-1));
            DateTime end = ParseDate(endDate, DateTime.Now);

            var customerDict = _fairstatementRepository.GetCustomerDict();
            var statementDict = _fairstatementRepository.GetStatementDict();

       
            var fairDataWithDates = _fairstatementRepository.GetFairDataWithDates(start, end);

            var fairItems = fairDataWithDates
                .GroupBy(x => x.FAIR_STATEMENT_CODE)
                .Select(g => g.OrderBy(x => x.BILL_DATE).First())
                .OrderByDescending(x => x.FAIR_STATEMENT_CODE)
                .Select(f =>
                {
                    string key = (f.FAIR_STATEMENT_CODE ?? "").Trim().ToLower();
                    string fairName = statementDict.ContainsKey(key) ? statementDict[key] : "-";

                    return new SelectListItem
                    {
                        Value = f.FAIR_STATEMENT_CODE,
                        Text = $"{f.FAIR_STATEMENT_CODE} - {fairName}"
                    };
                })
                .ToList();



            var fairDescDict = _fairstatementRepository.GetFairDescByStatementCode(statementCode);

            var rawData = _fairstatementRepository.GetFairDataTable(statementCode, start, end);

            var fairDataTable =
                rawData.GroupBy(x => new { x.upload.FAIR_ID, x.BILL_DATE })
                    .Select(group =>
                    {
                        var first = group.First().upload;

                        string codeKey = (first.FAIR_STATEMENT_CODE ?? "").Trim().ToLower();
                        string fairName = statementDict.TryGetValue(codeKey, out var fName) ? fName : first.FAIR_STATEMENT_CODE ?? "-";

                        string custKey = first.CUSTID?.Trim();
                        string custName = !string.IsNullOrEmpty(custKey) && customerDict.TryGetValue(custKey, out var cName)
                            ? $"{custKey} - {cName}"
                            : custKey ?? "-";


                        string fairDesc = fairDescDict.ContainsKey(first.FAIR_ID ?? 0)
                            ? fairDescDict[first.FAIR_ID ?? 0]
                            : "-";

                        string book10 = string.Join(",", group.Where(f => f.upload.STEP_ID == 10)
                                                 .Select(f => f.upload.BOOK_NO)
                                                 .Distinct());

                        string book20 = string.Join(",", group.Where(f => f.upload.STEP_ID == 20)
                                                 .Select(f => f.upload.BOOK_NO)
                                                 .Distinct());

                        var (downloadCount, logs) =
                            _downloadServices.ProcessDownloadLogs(first.FAIR_ID ?? 0, group.Key.BILL_DATE);

                        return new FairDataDTO
                        {
                            FAIR_ID = first.FAIR_ID ?? 0,
                            FAIR_STATEMENT_CODE = $"{first.FAIR_STATEMENT_CODE} - {fairName}",
                            CUSTID = custName,
                            FAIR_DESC = $"{first.FAIR_ID} - {fairDesc}",
                            BOOK_NO_STEP10 = string.IsNullOrEmpty(book10) ? "-" : book10,
                            BOOK_NO_STEP20 = string.IsNullOrEmpty(book20) ? "-" : book20,
                            BILL_DATE = group.Key.BILL_DATE,
                            DOWNLOADCOUNT = downloadCount,
                            DOWNLOAD_LOGS = logs
                        };
                    })
                    .OrderBy(f => f.BILL_DATE)
                    .ToList();


            return new UploadFairData
            {
                selectFairItems = fairItems,
                FairData = fairDataTable,
                SelectFairStatementCode = statementCode
            };
        }


        private DateTime ParseDate(string s, DateTime fallback)
        {
            return DateTime.TryParseExact(s, "dd/MM/yyyy",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var result)
                    ? result
                    : fallback;
        }

    }
}