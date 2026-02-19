using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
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
    public class DownloadServices : IDownloadServices
    {
        private readonly IDownloadRepository _downloadRepository;
        private readonly IMasterDataServices _masterDataServices;
        private readonly LogServices _logService;
        private readonly IWebHostEnvironment _env;
        private readonly fairdatabaseContext _context;
        private readonly LoadDataServices _loadDataServices;
        public DownloadServices(IDownloadRepository repository, IMasterDataServices masterDataServices, LogServices logService, IWebHostEnvironment env, fairdatabaseContext context, LoadDataServices loadDataServices)
        {
            _downloadRepository = repository;
            _masterDataServices = masterDataServices;
            _logService = logService;
            _env = env;
            _context = context;
            _loadDataServices = loadDataServices;
        }


          public List<SelectListItem> GetFairList(DateTime startDate, DateTime endDate)
    {
        var fairData = _downloadRepository.GetFairData(startDate, endDate);
        var statementDict = _masterDataServices.GetStatementDict();

        return fairData
            .Where(f => statementDict.ContainsKey((f.FAIR_STATEMENT_CODE ?? "").Trim().ToLower()))
            .GroupBy(f => f.FAIR_STATEMENT_CODE)
            .Select(g =>
            {
                var code = g.Key.Trim().ToLower();
                return new SelectListItem
                {
                    Value = g.Key,
                    Text = $"{g.Key} - {statementDict[code]}"
                };
            })
            .OrderByDescending(x => x.Value)
            .ToList();
    }


        public (int downloadCount, List<DownloadLog> logs)
      ProcessDownloadLogs(int fairId, DateTime? billDate)
        {
            int downloadCount = 0;
            List<DownloadLog> logList = new();

            if (!billDate.HasValue)
                return (0, new List<DownloadLog>());

            var allLogs = _downloadRepository.GetDownloadLogs();
            var users = _downloadRepository.GetUsersLookup();

            foreach (var log in allLogs)
            {
               
                var match = Regex.Match(log.LOG_DETAIL, @"DOWNLOAD FAIR ID\s*:\s*(\d+)");
                if (!match.Success) continue;

                int fairIdInLog = int.Parse(match.Groups[1].Value);
                if (fairIdInLog != fairId) continue;

              
                int detailIndex = log.LOG_DETAIL.IndexOf("DETAIL:");
                if (detailIndex < 0) continue;

                string jsonText = log.LOG_DETAIL.Substring(detailIndex + "DETAIL:".Length).Trim();

                List<DownloadDetail> details;
                try
                {
                    details = JsonSerializer.Deserialize<List<DownloadDetail>>(jsonText);
                }
                catch
                {
                    continue; 
                }

                if (details == null) continue;

              
                int count = details.Count(d =>
                    DateTime.TryParse(d.BILL_DATE, out var dt) &&
                    dt.Date == billDate.Value.Date);

                if (count == 0) continue;

                downloadCount += count;

         
                users.TryGetValue(log.CREATED_BY, out var userInfo);

                logList.Add(new DownloadLog
                {
                    CREATED_BY = log.CREATED_BY,
                    CREATED_ON = log.CREATED_ON,
                    EMP_NAME = userInfo.Name,
                    EMP_SURNAME = userInfo.Surname
                });
            }

            return (downloadCount, logList);
        }
        public List<SelectListItem> SearchFairList(DateTime? startDate, DateTime? endDate)
    {
        var fairData = _downloadRepository.GetFairData(startDate, endDate);
        var statementDict = _masterDataServices.GetStatementDict();

        return fairData
            .Where(f =>
            {
                var code = (f.FAIR_STATEMENT_CODE ?? "").Trim().ToLower();
                return statementDict.ContainsKey(code);
            })
            .GroupBy(x => x.FAIR_STATEMENT_CODE)
            .Select(g =>
            {
                var latest = g.OrderByDescending(x => x.BILL_DATE).First();
                var code = latest.FAIR_STATEMENT_CODE.Trim().ToLower();
                return new SelectListItem
                {
                    Value = latest.FAIR_STATEMENT_CODE,
                    Text = $"{latest.FAIR_STATEMENT_CODE} - {statementDict[code]}"
                };
            })
            .OrderByDescending(x => x.Value)
            .ToList();
    }



        public byte[] ExportErrorTableToExcel(string htmlTable, string fairCode)
        {
            var doc = _downloadRepository.LoadHtmlTable(htmlTable);

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.AddWorksheet("Sheet1");
                int row = 1;

                var sections = doc.DocumentNode.SelectNodes("//h5");

                if (sections != null)
                {
                    foreach (var section in sections)
                    {
                     
                        worksheet.Cell(row, 1).Value = section.InnerText.Trim();
                        worksheet.Cell(row, 1).Style.Font.Bold = true;
                        worksheet.Cell(row, 1).Style.Font.FontSize = 16;
                        worksheet.Cell(row, 1).Style.Font.FontColor = XLColor.White;
                        worksheet.Cell(row, 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#e51c23");
                        worksheet.Range(row, 1, row, 5).Merge();
                        row += 2;

                  
                        var table = section.NextSibling;
                        while (table != null && table.Name != "table")
                            table = table.NextSibling;

                        if (table != null)
                        {
                            var headers = table.SelectNodes(".//thead/tr/th");
                            var rows = table.SelectNodes(".//tbody/tr");

                   
                            if (headers != null)
                            {
                                for (int i = 0; i < headers.Count; i++)
                                {
                                    var cell = worksheet.Cell(row, i + 1);
                                    cell.Value = headers[i].InnerText.Trim();
                                    cell.Style.Font.Bold = true;
                                    cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#e0e0e0");
                                    cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                                    cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

                                    if (i == 3)
                                        cell.Style.Font.FontColor = XLColor.FromHtml("#e51c23");
                                }
                                row++;
                            }

                            if (rows != null)
                            {
                                foreach (var r in rows)
                                {
                                    var cells = r.SelectNodes("./td");
                                    for (int i = 0; i < cells.Count; i++)
                                    {
                                        var cell = worksheet.Cell(row, i + 1);
                                        cell.Value = cells[i].InnerText.Trim();
                                        cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

                                        if (i == 3)
                                            cell.Style.Font.FontColor = XLColor.FromHtml("#e51c23");
                                    }
                                    row++;
                                }
                            }

                            row += 2;
                        }
                    }
                }

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return stream.ToArray();  
                }
            }
        }
    }
}