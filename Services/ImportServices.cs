using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using FairControlManagement.DTO;
using FairControlManagement.Interfaces;
using FairControlManagement.Models;
using FairControlManagement.Repositories;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FairControlManagement.Services
{
    public class ImportServices : IImportServices
    {
        private readonly IImportRepository _importRepository;
        private readonly IImportSaveRepository _importsaveRepository;
        private readonly IMasterDataServices _masterDataServices;
        private readonly LogServices _logService;
        private readonly IWebHostEnvironment _env;
        public ImportServices(IImportRepository repository, IMasterDataServices masterDataServices, LogServices logService, IWebHostEnvironment env, IImportSaveRepository importsaveRepository)
        {
            _importRepository = repository;
            _masterDataServices = masterDataServices;
            _logService = logService;
            _env = env;
            _importsaveRepository = importsaveRepository;
        }

        public UploadFairData LoadIndexPage(List<int> roleIds)
        {
            if (!roleIds.Contains(1) && !roleIds.Contains(2))
                return null;

            DateTime startDate = DateTime.Now.AddMonths(-1);
            DateTime endDate = DateTime.Now;

            var fairs = _importRepository.GetFairList(startDate, endDate);
            List<FairDataDTO> fairData = GenerateFairData();

            return new UploadFairData
            {
                selectFairItems = fairs,
                FairData = fairData
            };
        }

        public UploadFairData SearchFair(DateTime? startDate, DateTime? endDate, string fairDesc)
        {
            var fairs = _importRepository.SearchFairList(startDate, endDate);
            List<FairDataDTO> fairData = GenerateFairData();

            return new UploadFairData
            {
                selectFairItems = fairs,
                FairData = fairData
            };
        }

        public string GetFairHeadType(int fairId)
        {
            return _importRepository.GetFairHeadType(fairId);
        }


        public object GetFileStatus()
        {
            try
            {
                return new
                {
                    success = true,
                    totalBookNo = _importRepository.GetTotalBookNo(),
                    totalFiles = _importRepository.GetTotalFiles(),
                    totalSuccess = _importRepository.GetTotalSuccess(),
                    totalError = _importRepository.GetTotalError()
                };
            }
            catch (Exception)
            {
                return new
                {
                    success = false,
                    message = "เกิดข้อผิดพลาดในการดึงข้อมูลไฟล์"
                };
            }
        }
        public List<FairDataDTO> GenerateFairData()
        {
            var tempTotalList = _importRepository.GetTempTotal();
            var tempOrderList = _importRepository.GetTempOrder();
            var tempTaxList = _importRepository.GetTempTax();
            var employees = _importRepository.GetEmployees();
            var importFiles = _importRepository.GetImportFiles();

            var customersDict = _masterDataServices.GetCustomersDict();
            var statementDict = _masterDataServices.GetStatementDict();

            string pattern = @"\d+";

            var fairDataTable = importFiles
                .GroupBy(f => Regex.Match(f.FILE_NAME, pattern).Value)
                .SelectMany(group =>
                {
                    var bookId = group.Key;

                    var totalFile = group.FirstOrDefault(f =>
                        f.FILE_NAME.Contains("TOTAL") || f.FILE_NAME.Contains("STOT"));

                    var orderFile = group.FirstOrDefault(f =>
                        f.FILE_NAME.Contains("ORDER") || f.FILE_NAME.Contains("SORD"));

                    var taxFile = group.FirstOrDefault(f =>
                        f.FILE_NAME.Contains("TAX") || f.FILE_NAME.Contains("STAX"));

                    var bookTotalList = tempTotalList
                        .Where(t => Regex.Match(t.FILE_NAME, pattern).Value == bookId && t.BILL_STATUS != "cancelled")
                        .ToList();

                    var bookOrderList = tempOrderList
                        .Where(o => Regex.Match(o.FILE_NAME, pattern).Value == bookId && o.BILL_STATUS != "cancelled")
                        .ToList();

                    var bookTaxList = tempTaxList
                        .Where(t => Regex.Match(t.FILE_NAME, pattern).Value == bookId)
                        .ToList();

                    var fileList = new List<FairDataDTO>();
                    string validationMessage = "";

              

                    if (bookTotalList.Any() && bookOrderList.Any())
                    {
                        int totalBillNo = bookTotalList.Count();
                        int orderBillNo = bookOrderList
                            .Where(o => !string.IsNullOrWhiteSpace(o.BILL_NO))
                            .Select(o => o.BILL_NO)
                            .Distinct()
                            .Count();

                        if (totalBillNo != orderBillNo)
                            validationMessage += "❌ Total Bill ไม่ตรงกัน <br/>";
                    }

                    if (bookTotalList.Any() && bookOrderList.Any())
                    {
                        int? totalQty = bookTotalList.Sum(t => t.TOTAL_QTY ?? 0);
                        int? orderQty = bookOrderList.Sum(o => o.TOTAL_QTY ?? 0);

                        if (totalQty != orderQty)
                            validationMessage += "❌ Total Qty ไม่ตรงกัน <br/>";
                    }

                    if (bookTotalList.Any() && bookOrderList.Any())
                    {
                        decimal totalAmt = bookTotalList.Sum(t => t.TOTAL_NETAMT_INCVAT ?? 0);
                        decimal orderAmt = bookOrderList.Sum(o => o.NETAMOUNT_INCVAT ?? 0);

                        if (totalAmt != orderAmt)
                            validationMessage += "❌ Total SumAmount ไม่ตรงกัน <br/>";
                    }


                    if (bookTotalList.Any(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID)))
                    {
                        int? totalQtyTax = bookTotalList
                            .Where(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID))
                            .Sum(t => t.TOTAL_QTY ?? 0);

                        int? taxQty = bookTaxList
                            .Where(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID))
                            .Sum(t => t.TOTAL_QTY ?? 0);

                        if (totalQtyTax != taxQty)
                            validationMessage += "❌ TotalQty BillTax ไม่ตรงกัน <br/>";
                    }


                    if (bookTotalList.Any(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID)))
                    {
                        int billTotal = bookTotalList.Count(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID));
                        int billTax = bookTaxList.Count(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID));

                        if (billTotal != billTax)
                            validationMessage += "❌ Total BillTax ไม่ตรงกัน <br/>";
                    }

      
                    if (bookTotalList.Any(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID)))
                    {
                        decimal sumBillTotal = bookTotalList
                            .Where(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID))
                            .Sum(t => t.TOTAL_NETAMT_INCVAT ?? 0);

                        decimal sumBillTax = bookTaxList.Sum(t => t.TOTAL_NETAMT_INCVAT ?? 0);

                        if (sumBillTotal != sumBillTax)
                            validationMessage += "❌ Sum Amount BillTax ไม่ตรงกัน <br/>";
                    }

                    if (string.IsNullOrEmpty(validationMessage))
                        validationMessage = "✅ ข้อมูลถูกต้อง";

                 

                    if (totalFile != null)
                    {
                        var emp = employees.FirstOrDefault(e => e.EMP_ID == totalFile.CREATED_BY);
                        string createdBy = emp != null
                            ? $"{totalFile.CREATED_BY} - {emp.EMP_NAME} {emp.EMP_SURNAME}"
                            : totalFile.CREATED_BY;

                        fileList.Add(new FairDataDTO
                        {
                            FILE_ID = totalFile.FILE_ID,
                            FAIR_STATEMENT_CODE = statementDict.TryGetValue(
                                (totalFile.FAIR_STATEMENT_CODE ?? "").Trim().ToLower(),
                                out var fairName)
                                ? $"{totalFile.FAIR_STATEMENT_CODE} - {fairName}"
                                : totalFile.FAIR_STATEMENT_CODE ?? "-",
                            CUSTID = customersDict.TryGetValue(totalFile.CUSTID, out var cust)
                                ? $"{totalFile.CUSTID} - {cust}"
                                : totalFile.CUSTID ?? "-",
                            FAIR_ID = (int)totalFile.FAIR_ID,
                            FILE_NAME = totalFile.FILE_NAME,
                            FILE_STATUS = totalFile.FILE_STATUS,
                            BOOK_ID = bookId,
                            CREATED_BY = createdBy,
                            CREATED_ON = totalFile.CREATED_ON?.Date,
                            BILL_NO = bookTotalList.Any() ? bookTotalList.Count().ToString() : "-",
                            BILL_DATE = bookTotalList.Any(t => t.BILL_DATE.HasValue)
                                ? bookTotalList.Max(t => t.BILL_DATE)?.Date
                                : null,
                            TOTAL_QTY = bookTotalList.Sum(t => t.TOTAL_QTY ?? 0),
                            TOTAL_AMT_INCVAT = bookTotalList.Sum(t => t.TOTAL_NETAMT_INCVAT ?? 0),
                            TOTAL_AMT_EXCVAT = bookTotalList
                                .Where(t => string.IsNullOrWhiteSpace(t.BILL_TAX_ID))
                                .Sum(t => t.TOTAL_NETAMT_INCVAT ?? 0),
                            BILL_TAX_ID = bookTotalList.Count(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID)).ToString(),
                            TOTAL_QTY_BILLTAX = bookTotalList
                                .Where(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID))
                                .Sum(t => t.TOTAL_QTY ?? 0),
                            TOTAL_NETAMT_INCVAT = bookTotalList
                                .Where(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID))
                                .Sum(t => t.TOTAL_AMT_INCVAT ?? 0),
                            VALIDATION_MESSAGE = validationMessage
                        });
                    }

                    if (orderFile != null)
                    {
                        fileList.Add(new FairDataDTO
                        {
                            FILE_ID = orderFile.FILE_ID,
                            FAIR_STATEMENT_CODE = orderFile.FAIR_STATEMENT_CODE ?? "-",
                            FAIR_ID = (int)orderFile.FAIR_ID,
                            FILE_NAME = orderFile.FILE_NAME,
                            FILE_STATUS = orderFile.FILE_STATUS,
                            BOOK_ID = bookId,
                            CUSTID = orderFile.CUSTID ?? "-",
                            BILL_NO = bookOrderList.Any()
                                ? bookOrderList
                                    .Where(o => !string.IsNullOrWhiteSpace(o.BILL_NO))
                                    .Select(o => o.BILL_NO)
                                    .Distinct()
                                    .Count()
                                    .ToString()
                                : "-",
                            BILL_DATE = bookOrderList.Any(t => t.BILL_DATE.HasValue)
                                ? bookOrderList.Max(t => t.BILL_DATE)?.Date
                                : null,
                            TOTAL_QTY = bookOrderList.Sum(o => o.TOTAL_QTY ?? 0),
                            TOTAL_AMT_INCVAT = bookOrderList.Sum(o => o.NETAMOUNT_INCVAT ?? 0),
                            BILL_TAX_ID = "-",
                            TOTAL_NETAMT_INCVAT = 0,
                            VALIDATION_MESSAGE = validationMessage
                        });
                    }

                    if (taxFile != null)
                    {
                        fileList.Add(new FairDataDTO
                        {
                            FILE_ID = taxFile.FILE_ID,
                            FAIR_STATEMENT_CODE = taxFile.FAIR_STATEMENT_CODE ?? "-",
                            FAIR_ID = (int)taxFile.FAIR_ID,
                            FILE_NAME = taxFile.FILE_NAME,
                            FILE_STATUS = taxFile.FILE_STATUS,
                            BOOK_ID = bookId,
                            CUSTID = taxFile.CUSTID ?? "-",
                            BILL_NO = "-",
                            TOTAL_QTY = 0,
                            TOTAL_AMT_INCVAT = 0,
                            BILL_DATE = bookTaxList.Any(t => t.BILL_DATE.HasValue)
                                ? bookTaxList.Max(t => t.BILL_DATE)?.Date
                                : null,
                            BILL_TAX_ID = bookTaxList.Count(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID)).ToString(),
                            TOTAL_QTY_BILLTAX = bookTaxList.Sum(t => t.TOTAL_QTY ?? 0),
                            TOTAL_NETAMT_INCVAT = bookTaxList.Sum(t => t.TOTAL_NETAMT_INCVAT ?? 0),
                            TOTAL_NETAMT_EXCVAT = bookTaxList.Sum(t => t.TOTAL_NETAMT_EXCVAT ?? 0),
                            VALIDATION_MESSAGE = validationMessage
                        });
                    }

                    return fileList;
                })
                .ToList();

      
            foreach (var file in fairDataTable)
            {
                var importFile = importFiles.FirstOrDefault(f => f.FILE_ID == file.FILE_ID);
                if (importFile != null)
                {
                    importFile.TOTAL_BILL = file.BILL_NO == "-" ? 0 : int.Parse(file.BILL_NO);
                    importFile.TOTAL_QTY = file.TOTAL_QTY ?? 0;
                    importFile.TOTAL_AMOUNT = file.TOTAL_AMT_INCVAT ?? 0;
                    importFile.TOTAL_AMT_EXCVAT = file.TOTAL_AMT_EXCVAT ?? 0;
                    importFile.TOTAL_BILLTAX = file.BILL_TAX_ID == "-" ? 0 : int.Parse(file.BILL_TAX_ID);
                    importFile.TOTAL_QTY_BILLTAX = file.TOTAL_QTY_BILLTAX ?? 0;
                    importFile.SUM_AMT_BILLTAX = file.TOTAL_NETAMT_INCVAT ?? 0;
                    importFile.SUM_EXCAMT_BILLTAX = file.TOTAL_NETAMT_EXCVAT ?? 0;
                    importFile.BILL_DATE = file.BILL_DATE?.Date;

                    _importRepository.UpdateImportFile(importFile);
                }
            }

            _importRepository.SaveChanges();
            return fairDataTable;
        }

        public UploadFairData GetFileDetail(int fileId)
        {
            var file = _importRepository.GetImportFiles()
                         .FirstOrDefault(f => f.FILE_ID == fileId && f.FLAG_DEL == "0");

            if (file == null) return null;

            var model = new UploadFairData
            {
                FileName = file.FILE_NAME
            };

            if (file.FILE_NAME.StartsWith("TOTAL") || file.FILE_NAME.StartsWith("STOT"))
            {
                model.ImportTempTotalFile = _importRepository.GetTempTotal()
                    .Where(f => f.FILE_ID == fileId && f.FLAG_DEL == "0").ToList();
            }
            else if (file.FILE_NAME.StartsWith("ORDER") || file.FILE_NAME.StartsWith("SORD"))
            {
                model.ImportTempOrderFile = _importRepository.GetTempOrder()
                    .Where(f => f.FILE_ID == fileId && f.FLAG_DEL == "0").ToList();
            }
            else if (file.FILE_NAME.StartsWith("TAX") || file.FILE_NAME.StartsWith("STAX"))
            {
                model.ImportTempTaxFile = _importRepository.GetTempTax()
                    .Where(f => f.FILE_ID == fileId && f.FLAG_DEL == "0").ToList();
            }

            return model;
        }

        public async Task<bool> DeleteBookAsync(string bookNo, string empId, string url, string ip)
        {
            var files = _importRepository.GetImportFiles()
                         .Where(f => f.BOOK_NO == bookNo && f.FILE_STATUS == "E" && f.FLAG_DEL != "1")
                         .ToList();

            if (!files.Any()) return false;

            using var transaction = _importRepository.BeginTransaction();
            try
            {
                _importRepository.DeleteTempFiles(bookNo);
                _importRepository.DeleteTempTotalFiles(bookNo);
                _importRepository.DeleteTempOrderFiles(bookNo);
                _importRepository.DeleteTempTaxFiles(bookNo);

                transaction.Commit();

                await _logService.SaveLog("DELETE", $"DELETE BOOKNO: {bookNo}", "ลบข้อมูลสำเร็จ", empId, url, ip);

             
                string[] subFolders = { "TWC", "SRP" };
                foreach (var subFolder in subFolders)
                {
                    string uploadsPath = Path.Combine(_env.WebRootPath, "uploads", subFolder);
                    if (Directory.Exists(uploadsPath))
                    {
                        foreach (var file in Directory.GetFiles(uploadsPath))
                        {
                            string fileName = Path.GetFileName(file);
                            if (files.Any(f => f.FILE_NAME == fileName))
                            {
                                System.IO.File.Delete(file);
                            }
                        }
                    }
                }

                return true;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }
        public List<FairDataDTO> GetFairListDate(DateTime startDate, DateTime endDate)
        {
            var fairs = _importRepository.GetFairListDate(startDate, endDate);
            return fairs.Select(f => new FairDataDTO
            {
                FAIR_ID = f.FAIR_ID,
                FAIR_DESC = f.FAIR_DESC,
                FAIR_START_DATE = f.FAIR_START_DATE,
                FAIR_END_DATE = f.FAIR_END_DATE
            }).ToList();
        }


    }
}