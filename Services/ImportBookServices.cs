using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using DocumentFormat.OpenXml.Bibliography;
using FairControlManagement.Controllers;
using FairControlManagement.DTO;
using FairControlManagement.Interfaces;
using FairControlManagement.Models;
using FairControlManagement.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using NuGet.Protocol.Core.Types;

namespace FairControlManagement.Services
{
    public class ImportBookServices : IImportBookServices
    {
        private readonly IImportBookRepository _importBookRepository;
        private readonly IWebHostEnvironment _env;
        private readonly fairdatabaseContext _context;
        private readonly ILogger<ImportBookServices> _logger;
        private readonly LogServices _logService;
        private readonly IImportServices _importServices;

        public ImportBookServices(IImportBookRepository repository, IWebHostEnvironment env, fairdatabaseContext context, ILogger<ImportBookServices> logger, LogServices logService, IImportServices importServices)
        {
            _importBookRepository = repository;
            _env = env;
            _context = context;
            _logger = logger;
            _logService = logService;
            _importServices = importServices;
        }

        public async Task<ImportFairResult> ValidateUploadFilesAsync(UploadFairData data, string empId, string url, string ip)
        {
            var result = new ImportFairResult();


            if (IsMissingFairOrFiles(data, out string warningMessage, out bool showUploadButton))
            {
                await SelectFairItemsAsync(result, data.SelectFairId);
                result.UploadFairData = new UploadFairData
                {
                    selectFairItems = result.SelectFairItems,
                    FairData = _importServices.GenerateFairData(),
                    SelectFairId = data.SelectFairId
                };
                result.HasWarning = true;
                result.WarningMessage = warningMessage;
                result.ShowUploadButton = showUploadButton;
                return result;
            }

            if (!data.SelectFairId.HasValue)
                throw new ArgumentException("SelectFairId cannot be null");

            var fairHeadType = await _importBookRepository.GetFairHeadTypeAsync(data.SelectFairId.Value);
            var custId = await _importBookRepository.GetCustomerIdAsync(data.SelectFairId.Value);
            var fairCode = await _importBookRepository.GetFairStatementCodeAsync(data.SelectFairId.Value);
            var createdBy = await _importBookRepository.GetCreatedByAsync();

            var subFolder = fairHeadType == "10" ? "TWC" : "SRP";
            var uploadsPath = PrepareUploadsPath(subFolder);


            var fileRule = GetFairHeadType(fairHeadType);


            var duplicateBookFiles = new Dictionary<string, List<string>>();
            var bookIdFiles = new Dictionary<string, HashSet<string>>();
            bool hasNonDuplicateFiles = false;

            foreach (var file in data.files)
            {
                var fileName = Path.GetFileName(file.FileName);
                var match = System.Text.RegularExpressions.Regex.Match(fileName, fileRule.Pattern);
                if (!match.Success) continue;

                var fileType = match.Groups[1].Value;
                var bookId = match.Groups[2].Value;
                var isExistingFile = await _importBookRepository.IsFileExistingAsync(fileName);

                if (isExistingFile)
                {
                    if (!duplicateBookFiles.ContainsKey(bookId))
                        duplicateBookFiles[bookId] = new List<string>();
                    duplicateBookFiles[bookId].Add(fileName);
                }
                else
                {
                    if (!bookIdFiles.ContainsKey(bookId))
                        bookIdFiles[bookId] = new HashSet<string>();
                    bookIdFiles[bookId].Add(fileType);
                    hasNonDuplicateFiles = true;
                }
            }

            var incompleteBookFiles = bookIdFiles
            .Where(kv => !kv.Value.SetEquals(fileRule.ValidPrefixes))
            .Select(kv => kv.Key)
            .ToList();


            var completeBookIds = bookIdFiles
                .Where(kv => kv.Value.SetEquals(fileRule.ValidPrefixes))
                .Select(kv => kv.Key)
                .ToList();

            var warningMessages = new List<string>();

            if (duplicateBookFiles.Any())
            {
                warningMessages.AddRange(duplicateBookFiles
                    .Select(kvp => $"BOOKID {kvp.Key} ไม่สามารถอัปโหลดซ้ำได้ เนื่องจากมีข้อมูลในระบบแล้ว ถูกอัปโหลดโดยรหัสพนักงาน {createdBy}"));
            }

            if (incompleteBookFiles.Any())
            {
                warningMessages.AddRange(incompleteBookFiles.Select(b =>
                    $"BOOKID {b} ไม่ครบ {fileRule.ValidPrefixes.Length} ไฟล์"));
            }

            if (!completeBookIds.Any() && warningMessages.Any())
            {

                result.HasWarning = true;
                result.WarningMessage = string.Join(Environment.NewLine, warningMessages);
                result.ShowUploadButton = false;

                await SelectFairItemsAsync(result, data.SelectFairId);
                result.UploadFairData = new UploadFairData
                {
                    selectFairItems = result.SelectFairItems,
                    FairData = _importServices.GenerateFairData(),
                    SelectFairId = data.SelectFairId
                };
                return result;
            }


            var validFiles = data.files
                .Where(file =>
                {
                    var match = System.Text.RegularExpressions.Regex.Match(file.FileName, fileRule.Pattern);
                    return match.Success && completeBookIds.Contains(match.Groups[2].Value);
                })
                .ToList();


            var sortedFiles = validFiles
                .OrderBy(file =>
                {
                    var match = System.Text.RegularExpressions.Regex.Match(file.FileName, fileRule.Pattern);
                    return match.Success ? match.Groups[2].Value : null;
                })
                .ThenBy(file =>
                {

                    var fname = file.FileName.ToUpperInvariant();
                    foreach (var kv in fileRule.FileOrder)
                    {
                        if (fname.Contains(kv.Key)) return kv.Value;
                    }
                    return int.MaxValue;
                })
                .ToList();

            var importedFiles = new List<ImportFile>();

            if (sortedFiles.Any())
            {

                foreach (var file in sortedFiles)
                {
                    var filePath = Path.Combine(uploadsPath, file.FileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await file.CopyToAsync(stream);
                    }

                    var match = System.Text.RegularExpressions.Regex.Match(file.FileName, fileRule.Pattern);
                    var bookId = match.Success ? match.Groups[2].Value : null;

                    int numSheet = 1;
                    if (string.Equals(Path.GetExtension(file.FileName), ".fo", StringComparison.OrdinalIgnoreCase))
                    {
                        try
                        {
                            var xmlDoc = XDocument.Load(filePath);
                            numSheet = xmlDoc.Descendants("{http://www.w3.org/1999/XSL/Format}page-sequence").Count();
                        }
                        catch
                        {
                            numSheet = 1;
                        }
                    }

                    importedFiles.Add(new ImportFile
                    {
                        FILE_NAME = file.FileName,
                        CREATED_BY = empId,
                        FILE_STATUS = "U",
                        CREATED_ON = DateTime.Now,
                        FILE_PATH = $"/uploads/{subFolder}/" + file.FileName,
                        FAIR_ID = data.SelectFairId.Value,
                        NUM_SHEET = numSheet,
                        FAIR_STATEMENT_CODE = fairCode,
                        STEP_ID = 10,
                        FLAG_DEL = "0",
                        BOOK_NO = bookId,
                        FAIR_HEAD_TYPE = fairHeadType,
                        CUSTID = custId
                    });
                }


                await _importBookRepository.AddImportFilesAsync(importedFiles);
            }


            var fileDictionary = await _importBookRepository.GetFileDictionaryAsync(importedFiles);
            var filesToProcess = await _importBookRepository.GetFilesToProcessAsync(data.SelectFairId.Value);

            if (!filesToProcess.Any())
            {
                result.HasWarning = true;
                result.WarningMessage = "ไม่มีไฟล์ที่รอการประมวลผล";
                return result;
            }

            var filesByBookId = filesToProcess.GroupBy(f => f.BOOK_NO);


            foreach (var bookGroup in filesByBookId)
            {
                var tempTotalList = new List<ImportTempTotalFile>();
                var tempOrderList = new List<ImportTempOrderFile>();
                var tempTaxList = new List<ImportTempTaxFile>();

                foreach (var file in bookGroup)
                {
                    var fileFullPath = Path.Combine(uploadsPath, file.FILE_NAME);

                    try
                    {
                        using var stream = new FileStream(fileFullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                        using var reader = new StreamReader(stream, Encoding.GetEncoding("TIS-620"));
                        var content = await reader.ReadToEndAsync();
                        var lines = content.Split('\n');

                        foreach (var line in lines)
                        {
                            try
                            {
                                var fields = line.Split(',');
                                if (fields.Length < 14) continue;

                                int fileId = fileDictionary.ContainsKey(file.FILE_NAME) ? fileDictionary[file.FILE_NAME] : 0;
                                var flagDelValue = file.FLAG_DEL;

                                bool isTotalFile = (fairHeadType == "10" && file.FILE_NAME.StartsWith("TOTAL", StringComparison.OrdinalIgnoreCase)) ||
                                                   (fairHeadType == "20" && file.FILE_NAME.StartsWith("STOT", StringComparison.OrdinalIgnoreCase));

                                bool isOrderFile = (fairHeadType == "10" && file.FILE_NAME.StartsWith("ORDER", StringComparison.OrdinalIgnoreCase)) ||
                                                   (fairHeadType == "20" && file.FILE_NAME.StartsWith("SORD", StringComparison.OrdinalIgnoreCase));

                                bool isTaxFile = (fairHeadType == "10" && file.FILE_NAME.StartsWith("TAX", StringComparison.OrdinalIgnoreCase)) ||
                                                 (fairHeadType == "20" && file.FILE_NAME.StartsWith("STAX", StringComparison.OrdinalIgnoreCase));

                                if (isTotalFile)
                                {
                                    tempTotalList.Add(ImportTempTotalFile(fields, flagDelValue, fileId, file.FILE_NAME));
                                }
                                else if (isOrderFile)
                                {
                                    tempOrderList.Add(ImportTempOrderFile(fields, flagDelValue, fileId, file.FILE_NAME));
                                }
                                else if (isTaxFile)
                                {
                                    tempTaxList.Add(ImportTempTaxFile(fields, flagDelValue, fileId, file.FILE_NAME));
                                }
                            }
                            catch (Exception ex)
                            {
                                _logger.LogError(ex, "Error processing line: {Line}", line);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error processing file: {FileName}", file.FILE_NAME);
                        _context.ImportFiles.Update(file);
                    }
                }


                await _importBookRepository.AddTempTotalFilesAsync(tempTotalList);
                await _importBookRepository.AddTempOrderFilesAsync(tempOrderList);
                await _importBookRepository.AddTempTaxFilesAsync(tempTaxList);


                var maxBillTotal = tempTotalList
                    .Where(t => t.BILL_STATUS != "cancelled" &&
                                !string.IsNullOrWhiteSpace(t.BILL_NO) &&
                                t.BILL_NO.All(char.IsDigit))
                    .Select(t => int.Parse(t.BILL_NO))
                    .DefaultIfEmpty(0)
                    .Count();

                var maxBillOrder = tempOrderList
                    .Where(o => o.BILL_STATUS != "cancelled" &&
                                !string.IsNullOrWhiteSpace(o.BILL_NO) &&
                                o.BILL_NO.All(char.IsDigit))
                    .GroupBy(o => o.BOOK_NO)
                    .SelectMany(g => g.Select(o => o.BILL_NO).Distinct())
                    .Count();

                var sumQtyTotal = tempTotalList
                    .Where(t => t.BILL_STATUS != "cancelled")
                    .Sum(t => t.TOTAL_QTY ?? 0);

                var sumQtyOrder = tempOrderList
                    .Where(o => o.BILL_STATUS != "cancelled")
                    .Sum(o => o.TOTAL_QTY ?? 0);

                var totalBillTaxCount = tempTotalList
                    .Where(t => t.BILL_STATUS != "cancelled")
                    .Count(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID));

                var taxBillTaxCount = tempTaxList.Count(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID));

                var sumTotalAmountInvatTax = tempTotalList
                    .Where(t => t.BILL_STATUS != "cancelled" && !string.IsNullOrWhiteSpace(t.BILL_TAX_ID))
                    .Sum(t => t.TOTAL_NETAMT_INCVAT ?? 0);

                var sumTaxNetAmount = tempTaxList
                    .Where(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID))
                    .Sum(t => t.TOTAL_NETAMT_INCVAT ?? 0);

                bool isTaxDataValid = (totalBillTaxCount == taxBillTaxCount) &&
                                      (sumTotalAmountInvatTax == sumTaxNetAmount);


                foreach (var processedFile in bookGroup)
                {
                    processedFile.FILE_STATUS = (maxBillTotal == maxBillOrder &&
                                                 sumQtyTotal == sumQtyOrder &&
                                                 totalBillTaxCount == taxBillTaxCount &&
                                                 isTaxDataValid)
                        ? "P" : "E";

                    _context.ImportFiles.Update(processedFile);
                }

                await _context.SaveChangesAsync();
            }


            var uploadedBookNumbers = data.files
                .Select(f => Path.GetFileNameWithoutExtension(f.FileName))
                .Where(name => fileRule.ValidPrefixes.Any(p => name.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
                .Select(name =>
                {
                    var matchedPrefix = fileRule.ValidPrefixes.First(p => name.StartsWith(p, StringComparison.OrdinalIgnoreCase));
                    return name.Substring(matchedPrefix.Length);
                })
                .Distinct()
                .ToList();

            var bookNumbersStr = string.Join(",", uploadedBookNumbers);
            await _logService.SaveLog("UPLOAD", $"UPLOAD BOOK NO: {bookNumbersStr}", "อัปโหลดข้อมูลสำเร็จ", empId, url, ip);


            await SelectFairItemsAsync(result, data.SelectFairId);


            result.HasWarning = warningMessages.Any();
            result.WarningMessage = warningMessages.Any() ? string.Join(Environment.NewLine, warningMessages) : null;
            result.ShowUploadButton = true;
            result.UploadFairData = new UploadFairData
            {
                selectFairItems = result.SelectFairItems,
                FairData = _importServices.GenerateFairData()

            };

            return result;
        }
    

        private bool IsMissingFairOrFiles(UploadFairData data, out string warningMessage, out bool showUploadButton)
        {
            warningMessage = string.Empty;
            showUploadButton = true;

            bool noFair = data.SelectFairId == null || data.SelectFairId == 0;
            bool noFiles = data.files == null || data.files.Count == 0;

            if (noFair || noFiles)
            {
                if (noFair && noFiles)
                {
                    warningMessage = "Please Select FairName And Please Select Files";
                    showUploadButton = false;
                }
                else
                {
                    if (noFair)
                    {
                        warningMessage = "Please Select FairName";
                        showUploadButton = false;
                    }
                    if (noFiles)
                    {
                        if (!string.IsNullOrEmpty(warningMessage)) warningMessage += " and ";
                        warningMessage += "Please Select Files";
                        showUploadButton = false;
                    }
                }

                return true;
            }

            return false;
        }

        private async Task SelectFairItemsAsync(ImportFairResult result, int? selectFairId)
        {
            var startDate = DateTime.Now.AddMonths(-1);
            var endDate = DateTime.Now;
            var fairs = await _importBookRepository.GetFairsAsync(startDate, endDate);
            result.SelectFairItems = fairs.Select(f => new SelectListItem
            {
                Value = f.FAIR_ID.ToString(),
                Text = $"{f.FAIR_ID} - {f.FAIR_DESC} - ({f.FAIR_START_DATE:dd/MM/yyyy} - {f.FAIR_END_DATE:dd/MM/yyyy})"
            }).ToList();
        }

        private string PrepareUploadsPath(string subFolder)
        {
            var uploadsPath = Path.Combine(_env.WebRootPath ?? string.Empty, "uploads", subFolder);
            if (!Directory.Exists(uploadsPath)) Directory.CreateDirectory(uploadsPath);
            return uploadsPath;
        }

        private (string Pattern, string[] ValidPrefixes, Dictionary<string, int> FileOrder) GetFairHeadType(string fairHeadType)
        {
            if (fairHeadType == "10")
            {
                return (@"^(TOTAL|TAX|ORDER)(\d+)\.", new[] { "TOTAL", "TAX", "ORDER" }, new Dictionary<string, int> { { "TOTAL", 0 }, { "ORDER", 1 }, { "TAX", 2 } });
            }
            if (fairHeadType == "20")
            {
                return (@"^(STOT|SORD|STAX)(\d+)\.", new[] { "STOT", "SORD", "STAX" }, new Dictionary<string, int> { { "STOT", 0 }, { "SORD", 1 }, { "STAX", 2 } });
            }
            throw new InvalidOperationException("FAIR_HEAD_TYPE ไม่ถูกต้อง");
        }

       
        private ImportTempTotalFile ImportTempTotalFile(string[] fields, string flagDelValue, int fileId, string fileName)
        {
            return new ImportTempTotalFile
            {
                BOOK_NO = string.IsNullOrWhiteSpace(fields[0]) ? null : fields[0].Trim(),
                BILL_NO = string.IsNullOrWhiteSpace(fields[1]) ? null : fields[1].Trim(),
                BILL_DATE = string.IsNullOrWhiteSpace(fields[2]) ? (DateTime?)null :
                    DateTime.ParseExact(fields[2].Trim(), "yyyyMMdd", CultureInfo.InvariantCulture),
                TOTAL_QTY = string.IsNullOrWhiteSpace(fields[3]) ? (int?)null : int.Parse(fields[3].Trim()),
                TOTAL_AMT_INCVAT = string.IsNullOrWhiteSpace(fields[4]) ? (decimal?)null : decimal.Parse(fields[4].Trim()),
                TOTAL_NETAMT_INCVAT = string.IsNullOrWhiteSpace(fields[5]) ? (decimal?)null : decimal.Parse(fields[5].Trim()),
                CUST_PAY_AMT = string.IsNullOrWhiteSpace(fields[6]) ? (decimal?)null : decimal.Parse(fields[6].Trim()),
                CASHSHIRE_NAME = string.IsNullOrWhiteSpace(fields[7]) ? null : fields[7].Trim(),
                PAYMENT_TYPE = string.IsNullOrWhiteSpace(fields[8]) ? null : fields[8].Trim(),
                CREDITCARD_NO = string.IsNullOrWhiteSpace(fields[9]) ? (int?)null : int.Parse(fields[9].Trim()),
                COMPANY = string.IsNullOrWhiteSpace(fields[10]) ? null : fields[10].Trim(),
                EMP_ID = string.IsNullOrWhiteSpace(fields[11]) ? null : fields[11].Trim(),
                BILL_TAX_ID = string.IsNullOrWhiteSpace(fields[12]) ? null : fields[12].Trim(),
                BILL_STATUS = string.IsNullOrWhiteSpace(fields[13]) ? null : fields[13].Trim(),
                FLAG_DEL = flagDelValue,
                FILE_ID = fileId,
                FILE_NAME = fileName
            };
        }

        private ImportTempOrderFile ImportTempOrderFile(string[] fields, string flagDelValue, int fileId, string fileName)
        {
            return new ImportTempOrderFile
            {
                BOOK_NO = string.IsNullOrWhiteSpace(fields[0]) ? null : fields[0].Trim(),
                BILL_NO = string.IsNullOrWhiteSpace(fields[1]) ? null : fields[1].Trim(),
                LINE_ITEM = string.IsNullOrWhiteSpace(fields[2]) ? (int?)null : int.Parse(fields[2].Trim()),
                BILL_DATE = string.IsNullOrWhiteSpace(fields[3]) ? (DateTime?)null :
                    DateTime.ParseExact(fields[3].Trim(), "yyyyMMdd", CultureInfo.InvariantCulture),
                TOTAL_QTY = string.IsNullOrWhiteSpace(fields[4]) ? (int?)null : int.Parse(fields[4].Trim()),
                ITEM_SKU = string.IsNullOrWhiteSpace(fields[5]) ? null : fields[5].Trim(),
                PRICE_BEF_DIS_INCVAT = string.IsNullOrWhiteSpace(fields[6]) ? (decimal?)null : decimal.Parse(fields[6].Trim()),
                NETPRICE_INCVAT = string.IsNullOrWhiteSpace(fields[7]) ? (decimal?)null : decimal.Parse(fields[7].Trim()),
                AMOUNT_INVAT = string.IsNullOrWhiteSpace(fields[8]) ? (decimal?)null : decimal.Parse(fields[8].Trim()),
                DISCOUNT = string.IsNullOrWhiteSpace(fields[9]) ? (decimal?)null : decimal.Parse(fields[9].Trim()),
                NETAMOUNT_INCVAT = string.IsNullOrWhiteSpace(fields[10]) ? (decimal?)null : decimal.Parse(fields[10].Trim()),
                EMP_ID = string.IsNullOrWhiteSpace(fields[11]) ? null : fields[11].Trim(),
                DOCUMENT = string.IsNullOrWhiteSpace(fields[12]) ? null : fields[12].Trim(),
                BILL_STATUS = string.IsNullOrWhiteSpace(fields[13]) ? null : fields[13].Trim(),
                FLAG_DEL = flagDelValue,
                FILE_ID = fileId,
                FILE_NAME = fileName
            };
        }

        private ImportTempTaxFile ImportTempTaxFile(string[] fields, string flagDelValue, int fileId, string fileName)
        {
            return new ImportTempTaxFile
            {
                BOOK_NO = fields[0].Trim(),
                BILL_NO = fields[1].Trim(),
                BILL_DATE = string.IsNullOrWhiteSpace(fields[2])
                    ? (DateTime?)null
                    : DateTime.ParseExact(fields[2].Trim(), "yyyyMMdd", CultureInfo.InvariantCulture).Date,
                BILL_TAX_ID = string.IsNullOrWhiteSpace(fields[3]) ? null : fields[3].Trim(),
                CUSTOMER_ID_CARD = string.IsNullOrWhiteSpace(fields[4]) ? null : fields[4].Trim(),
                EMP_ID = string.IsNullOrWhiteSpace(fields[5]) ? null : fields[5].Trim(),
                TOTAL_NETAMT_INCVAT = string.IsNullOrWhiteSpace(fields[6]) ? (decimal?)null : decimal.Parse(fields[6].Trim()),
                VAT_AMT = string.IsNullOrWhiteSpace(fields[7]) ? (decimal?)null : decimal.Parse(fields[7].Trim()),
                TOTAL_NETAMT_EXCVAT = string.IsNullOrWhiteSpace(fields[8]) ? (decimal?)null : decimal.Parse(fields[8].Trim()),
                TOTAL_QTY = string.IsNullOrWhiteSpace(fields[9]) ? (int?)null : int.Parse(fields[9].Trim()),
                CUST_TEL = string.IsNullOrWhiteSpace(fields[10]) ? null : fields[10].Trim(),
                CUST_NAME = string.IsNullOrWhiteSpace(fields[11]) ? null : fields[11].Trim(),
                CUST_ADDR = string.IsNullOrWhiteSpace(fields[12]) ? null : fields[12].Trim(),
                CUST_POST = string.IsNullOrWhiteSpace(fields[13]) ? null : fields[13].Trim(),
                FLAG_DEL = flagDelValue,
                FILE_ID = fileId,
                FILE_NAME = fileName
            };
        }

    }
}
