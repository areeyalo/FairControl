using System.Globalization;
using System.Text.RegularExpressions;
using System.Text;
using System.Xml.Linq;
using FairControlManagement.DTO;
using FairControlManagement.Models;
using FairControlManagement.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;

namespace FairControlManagement.Controllers
{
    public class ImportController : Controller
    {
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<ImportController> _logger;
        private readonly fairdatabaseContext _context;
        private readonly fairexpensedatabaseContext _dbcontext;
        private readonly AuthenServices _authenService;
        private readonly LogServices _logService;

        public ImportController(ILogger<ImportController> logger, fairdatabaseContext context, fairexpensedatabaseContext dbcontext, LogServices logService, AuthenServices authenService, IWebHostEnvironment env)
        {
            _env = env;
            _logger = logger;
            _context = context;
            _dbcontext = dbcontext;
            _authenService = authenService;
            _logService = logService;
        }
        public ActionResult Index()
        {
            var userProfile = HttpContext.Session.GetString("UserProfile");
            if (string.IsNullOrEmpty(userProfile))
            {
                return RedirectToAction("Index", "Login");
            }
            string selectedRole = HttpContext.Session.GetString("SelectedRole");
            if (string.IsNullOrEmpty(selectedRole) || !(selectedRole == "1" || selectedRole == "9"))
            {
                HttpContext.Session.Remove("SelectedRole");
                HttpContext.Session.Remove("SelectedRoleName");
                return RedirectToAction("Index", "Role"); 
            }

            string rolesJson = HttpContext.Session.GetString("Roles");
            List<int> roleIds = rolesJson != null ? JsonConvert.DeserializeObject<List<int>>(rolesJson) : new List<int>();

            if (roleIds.Contains(1) || roleIds.Contains(2))
            {
                DateTime startDate = DateTime.Now.AddMonths(-1);
                DateTime endDate = DateTime.Now;

                var fairs = _context.FairData
                     .Where(f => f.FAIR_STATUS != "D" &&
                                 f.FAIR_START_DATE <= endDate && 
                                 f.FAIR_END_DATE >= startDate)  
                     .OrderByDescending(f => f.FAIR_END_DATE)
                     .Select(f => new SelectListItem
                     {
                         Value = f.FAIR_ID.ToString(),
                         Text = $"{f.FAIR_ID} - {f.FAIR_DESC} - ({f.FAIR_START_DATE:dd/MM/yyyy} - {f.FAIR_END_DATE:dd/MM/yyyy})"
                     })
                     .ToList();


                List<FairDataDTO> fairData = GetFairData();

                UploadFairData response = new UploadFairData
                {
                    selectFairItems = fairs,
                    FairData = fairData
                };

                ViewBag.FairList = fairs;
                return View("Index", response);
            }
            else
            {
                return RedirectToAction("Index", "Login");
            }
        }

        [HttpGet]
        public IActionResult Search(DateTime? startDate = null, DateTime? endDate = null, string fairDesc = "")
        {


            var fairs = _context.FairData
                .AsNoTracking()
                .Where(f => f.FAIR_STATUS != "D" &&
                            (startDate == null || f.FAIR_END_DATE >= startDate) &&  
                            (endDate == null || f.FAIR_START_DATE <= endDate)       
                      )
                .OrderByDescending(f => f.FAIR_END_DATE)
                .Select(f => new SelectListItem
                {
                    Value = f.FAIR_ID.ToString(),
                    Text = $"{f.FAIR_ID} - {f.FAIR_DESC} - ({f.FAIR_START_DATE:dd/MM/yyyy} - {f.FAIR_END_DATE:dd/MM/yyyy})"
                })
                .ToList();



            List<SelectListItem> list = new List<SelectListItem>();
            List<FairDataDTO> fairData = GetFairData();
            UploadFairData response = new UploadFairData
            {
                selectFairItems = fairs,
                FairData = fairData
            };


            ViewBag.FairList = fairs;
            ViewBag.StartDate = startDate?.ToString("dd/MM/yyyy");
            ViewBag.EndDate = endDate?.ToString("dd/MM/yyyy");
            ViewBag.SelectedFairDesc = fairDesc;

            return View("Index", response);
        }

        [HttpGet]
        public IActionResult GetFairHeadType(int fairId)
        {
            var fairHeadType = _context.FairData
                .Where(f => f.FAIR_ID == fairId)
                .Select(f => f.FAIR_HEAD_TYPE)
                .FirstOrDefault();

            if (fairHeadType != null)
            {
                return Json(new { success = true, fairHeadType });
            }
            else
            {
                return Json(new { success = false });
            }
        }



       
        [HttpPost]
        public async Task<IActionResult> Import([FromForm] UploadFairData data)
        {
            List<IFormFile> files = data.files;
            var userProfile = HttpContext.Session.GetString("UserProfile");
            string empId = HttpContext.Session.GetString("EMP_ID") ?? "Unknown";
            string url = HttpContext.Request.Path;
            string ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            if ((data.SelectFairId == null || data.SelectFairId == 0) || (files == null || files.Count == 0))
            {
                string warningMessage = "";
                bool showUploadButton = true;

                if (data.SelectFairId == null || data.SelectFairId == 0 && (files == null || files.Count == 0))
                {
                    warningMessage = "Please Select FairName And Please Select Files";
                    showUploadButton = false;
                }
                else
                {
                    if (data.SelectFairId == null || data.SelectFairId == 0)
                    {
                        warningMessage = "Please Select FairName";
                        showUploadButton = false;
                    }
                    if (files == null || files.Count == 0)
                    {
                        if (!string.IsNullOrEmpty(warningMessage))
                        {
                            warningMessage += " and ";
                        }
                        warningMessage += "Please Select Files";
                        showUploadButton = false;
                    }
                }


                DateTime startDate = DateTime.Now.AddMonths(-1);
                DateTime endDate = DateTime.Now;


                var fairs = _context.FairData
                    .Where(f => f.FAIR_START_DATE >= startDate && f.FAIR_END_DATE <= endDate && f.FAIR_STATUS != "D")
                    .OrderByDescending(f => f.FAIR_END_DATE)
                    .Select(f => new SelectListItem
                    {
                        Value = f.FAIR_ID.ToString(),
                        Text = $"{f.FAIR_ID} - {f.FAIR_DESC} - ({f.FAIR_START_DATE:dd/MM/yyyy} - {f.FAIR_END_DATE:dd/MM/yyyy})"
                    })
                    .ToList();

                List<FairDataDTO> fairData = GetFairData();
                UploadFairData respData = new UploadFairData()
                {
                    selectFairItems = fairs,
                    FairData = fairData,
                    SelectFairId = data.SelectFairId
                };

                ViewBag.FairList = fairs;
                
                if (!string.IsNullOrEmpty(warningMessage))
                {
                    ViewBag.WarningMessage = warningMessage;
                    ViewBag.ShowUploadButton = showUploadButton;
                 
                }
                return View("Index", respData);


            }



            var fairHeadType = _context.FairData
                        .Where(f => f.FAIR_ID == data.SelectFairId)
                        .Select(f => f.FAIR_HEAD_TYPE)
                        .FirstOrDefault();
            var CustomerId = _context.FairData
                       .Where(f => f.FAIR_ID == data.SelectFairId)
                       .Select(f => f.CUSTID)
                       .FirstOrDefault();
            var fairStateMentCode = _context.FairData
                       .Where(f => f.FAIR_ID == data.SelectFairId)
                       .Select(f => f.FAIR_STATEMENT_CODE)
                       .FirstOrDefault();
            var createdBy = _context.ImportFiles
             .Select(f => f.CREATED_BY)
             .Union(
                 _context.UploadsFile.Select(u => u.CREATED_BY)
             )
             .FirstOrDefault();


            string subFolder = fairHeadType == "10" ? "TWC" : "SRP";
            string uploadsPath = Path.Combine(_env.WebRootPath, "uploads", subFolder);


            if (!Directory.Exists(uploadsPath))
            {
                Directory.CreateDirectory(uploadsPath);
            }
           
            using (var transaction = _context.Database.BeginTransaction())
            {
                try
                {
                    List<ImportFile> importedFiles = new List<ImportFile>();
                    List<string> invalidFiles = new List<string>();
                    Dictionary<string, HashSet<string>> bookIdFiles = new Dictionary<string, HashSet<string>>();
                    string[] allowedExtensions = { ".fo" };


                    string pattern;
                    string[] validPrefixes;
                    Dictionary<string, int> fileOrder;

                    if (fairHeadType == "10")
                    {
                        validPrefixes = new[] { "TOTAL", "TAX", "ORDER" };
                        pattern = @"^(TOTAL|TAX|ORDER)(\d+)\.";
                        fileOrder = new Dictionary<string, int> { { "TOTAL", 0 }, { "ORDER", 1 }, { "TAX", 2 } };
                    }
                    else if (fairHeadType == "20")
                    {
                        validPrefixes = new[] { "STOT", "SORD", "STAX" };
                        pattern = @"^(STOT|SORD|STAX)(\d+)\.";
                        fileOrder = new Dictionary<string, int> { { "STOT", 0 }, { "SORD", 1 }, { "STAX", 2 } };
                    }
                    else
                    {
                        return Json(new { success = false, message = "FAIR_HEAD_TYPE ไม่ถูกต้อง" });
                    }
                    Dictionary<string, List<string>> duplicateBookFiles = new Dictionary<string, List<string>>();
                    bool hasNonDuplicateFiles = false;


                    foreach (var file in files)
                    {


                        string fileName = Path.GetFileName(file.FileName);

                        var match = System.Text.RegularExpressions.Regex.Match(fileName, pattern);
                        if (!match.Success) continue;

                        string fileType = match.Groups[1].Value;
                        string bookId = match.Groups[2].Value;
                        bool isExistingFile = _context.UploadsFile.Any(f => f.FILE_NAME == fileName && f.FLAG_DEL == "0") ||
                                              _context.ImportFiles.Any(f => f.FILE_NAME == fileName && f.FLAG_DEL == "0");

                        if (isExistingFile)
                        {

                            if (!duplicateBookFiles.ContainsKey(bookId))
                            {
                                duplicateBookFiles[bookId] = new List<string>();
                            }
                            duplicateBookFiles[bookId].Add(fileName);
                        }
                        else
                        {

                            if (!bookIdFiles.ContainsKey(bookId))
                            {
                                bookIdFiles[bookId] = new HashSet<string>();
                            }
                            bookIdFiles[bookId].Add(fileType);
                            hasNonDuplicateFiles = true;
                        }
                    }


                    if (duplicateBookFiles.Any())
                    {
                        var warningMessages = duplicateBookFiles
                            .Select(kvp => $"BOOKID {kvp.Key} ไม่สามารถอัปโหลดซ้ำได้ เนื่องจากมีข้อมูลในระบบแล้ว ถูกอัปโหลดโดยรหัสพนักงาน {createdBy}")
                            .ToList();

                        ViewBag.WarningMessage = string.Join(Environment.NewLine, warningMessages);




                        var Fairs = _context.FairData
                          .Where(f => f.FAIR_ID == data.SelectFairId)
                          .Select(f => new SelectListItem
                          {
                              Value = f.FAIR_ID.ToString(),
                              Text = $"{f.FAIR_ID} - {f.FAIR_DESC} - ({f.FAIR_START_DATE:dd/MM/yyyy} - {f.FAIR_END_DATE:dd/MM/yyyy})"
                          })
                          .ToList();

                        List<FairDataDTO> FairData = GetFairData();
                        UploadFairData respData = new UploadFairData()
                        {
                            selectFairItems = Fairs,
                            FairData = FairData
                        };

                        if (!hasNonDuplicateFiles)
                        {
                            ViewBag.ShowUploadButton = false;
                            return View("Index", respData);
                        }
                    }


                    if (hasNonDuplicateFiles)
                    {

                        HashSet<string> completeBookIds = new HashSet<string>();
                        List<string> missingFiles = new List<string>();
                        foreach (var bookId in bookIdFiles.Keys)
                        {
                            if (bookIdFiles[bookId].SetEquals(validPrefixes))
                            {
                                completeBookIds.Add(bookId);
                            }
                            else
                            {
                                missingFiles.Add($"BookID {bookId} ขาดไฟล์บางประเภท");
                            }
                        }

                        if (completeBookIds.Count == 0)
                        {
                            ViewBag.WarningMessage = "ไม่มีไฟล์ที่สามารถอัปโหลดได้ เพราะไม่ครบตาม BookID ที่กำหนด";
                            var Fairs = _context.FairData
                          .Where(f => f.FAIR_ID == data.SelectFairId)
                          .Select(f => new SelectListItem
                          {
                              Value = f.FAIR_ID.ToString(),
                              Text = $"{f.FAIR_ID} - {f.FAIR_DESC} - ({f.FAIR_START_DATE:dd/MM/yyyy} - {f.FAIR_END_DATE:dd/MM/yyyy})"
                          })
                          .ToList();

                            List<FairDataDTO> FairData = GetFairData();
                            UploadFairData respData = new UploadFairData()
                            {
                                selectFairItems = Fairs,
                                FairData = FairData
                            };


                            ViewBag.ShowUploadButton = false;
                            return View("Index", respData);
                        }

                        var validFiles = files.Where(file =>
                        {
                            var match = System.Text.RegularExpressions.Regex.Match(file.FileName, pattern);
                            if (match.Success)
                            {
                                string bookId = match.Groups[2].Value;
                                return completeBookIds.Contains(bookId);
                            }
                            return false;
                        }).ToList();


                        var sortedFiles = validFiles
                          .OrderBy(file =>
                          {
                              var match = System.Text.RegularExpressions.Regex.Match(file.FileName, pattern);
                              string bookId = match.Success ? match.Groups[2].Value : null;
                              return bookId;
                          })
                          .ThenBy(file =>
                          {
                              if (fairHeadType == "10")
                              {
                                  if (file.FileName.Contains("TOTAL")) return 0;
                                  if (file.FileName.Contains("ORDER")) return 1;
                                  if (file.FileName.Contains("TAX")) return 2;
                              }
                              else if (fairHeadType == "20")
                              {
                                  if (file.FileName.Contains("STOT")) return 0;
                                  if (file.FileName.Contains("SORD")) return 1;
                                  if (file.FileName.Contains("STAX")) return 2;
                              }
                              return 3;
                          });


                        foreach (var file in sortedFiles)
                        {
                            string filePath = Path.Combine(uploadsPath, file.FileName);


                            using (var stream = new FileStream(filePath, FileMode.Create))
                            {
                                file.CopyTo(stream);
                            }

                            var match = System.Text.RegularExpressions.Regex.Match(file.FileName, pattern);
                            string bookId = match.Success ? match.Groups[2].Value : null;

                            int numSheet = 1;

                            if (Path.GetExtension(file.FileName).ToLower() == ".fo")
                            {
                                try
                                {
                                    XDocument xmlDoc = XDocument.Load(filePath);
                                    numSheet = xmlDoc.Descendants("{http://www.w3.org/1999/XSL/Format}page-sequence").Count();
                                }
                                catch (Exception ex)
                                {
                                    numSheet = 1;
                                }
                            }

                            importedFiles.Add(new ImportFile
                            {
                                FILE_NAME = file.FileName,
                                CREATED_BY =empId,
                                FILE_STATUS = "U",
                                CREATED_ON = DateTime.Now,
                                FILE_PATH = $"/uploads/{subFolder}/" + file.FileName,
                                FAIR_ID = data.SelectFairId,
                                NUM_SHEET = numSheet,
                                FAIR_STATEMENT_CODE = fairStateMentCode,
                                STEP_ID = 10,
                                FLAG_DEL = "0",
                                BOOK_NO = bookId,
                                FAIR_HEAD_TYPE = fairHeadType,
                                CUSTID = CustomerId

                            });
                        }

                        _context.ImportFiles.AddRange(importedFiles);
                        _context.SaveChanges();

                    }

                    else
                    {


                        return View("Index");
                    }

                    var fileDictionary = importedFiles.ToDictionary(file => file.FILE_NAME, file => file.FILE_ID);

                    var filesToProcess = _context.ImportFiles.Where(f => f.FILE_STATUS == "U").ToList();



                    if (!filesToProcess.Any())
                    {

                        return BadRequest(new { success = false, message = "ไม่มีไฟล์ที่รอการประมวลผล" });
                    }


                    var filesByBookId = filesToProcess.GroupBy(f => f.BOOK_NO);


                    foreach (var bookGroup in filesByBookId)
                    {
                        List<ImportTempTotalFile> tempTotalList = new();
                        List<ImportTempOrderFile> tempOrderList = new();
                        List<ImportTempTaxFile> tempTaxList = new();

                        foreach (var file in bookGroup)
                        {
                            string filePath = file.FILE_PATH;
                            string fileName = file.FILE_NAME;
                            string fileFullPath = Path.Combine(uploadsPath, fileName);

                            try
                            {
                                using (var stream = new FileStream(fileFullPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                                using (var reader = new StreamReader(stream, Encoding.GetEncoding("TIS-620")))
                                {
                                    var lines = reader.ReadToEnd().Split('\n');

                                    foreach (var line in lines)
                                    {
                                        try
                                        {

                                            var fields = line.Split(',');

                                            if (fields.Length < 14) continue;
                                            int fileId = fileDictionary.ContainsKey(fileName) ? fileDictionary[fileName] : 0;

                                            var flagDelValue = _context.ImportFiles
                                            .Where(f => f.FILE_ID == fileId)
                                            .Select(f => f.FLAG_DEL)
                                            .FirstOrDefault();

                                            bool isTotalFile = (fairHeadType == "10" && fileName.StartsWith("TOTAL")) || (fairHeadType == "20" && fileName.StartsWith("STOT"));
                                            bool isOrderFile = (fairHeadType == "10" && fileName.StartsWith("ORDER")) || (fairHeadType == "20" && fileName.StartsWith("SORD"));
                                            bool isTaxFile = (fairHeadType == "10" && fileName.StartsWith("TAX")) || (fairHeadType == "20" && fileName.StartsWith("STAX"));
                                            if (isTotalFile)
                                            {

                                                ImportTempTotalFile total = new ImportTempTotalFile
                                                {
                                                    BOOK_NO = string.IsNullOrWhiteSpace(fields[0]) ? null : fields[0].Trim(),
                                                    BILL_NO = string.IsNullOrWhiteSpace(fields[1]) ? null : fields[1].Trim(),
                                                    BILL_DATE = string.IsNullOrWhiteSpace(fields[2]) ? (DateTime?)null : DateTime.ParseExact(fields[2].Trim(), "yyyyMMdd", CultureInfo.InvariantCulture),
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

                                                tempTotalList.Add(total);
                                            }
                                            else if (isOrderFile)
                                            {
                                                ImportTempOrderFile order = new ImportTempOrderFile
                                                {
                                                    BOOK_NO = string.IsNullOrWhiteSpace(fields[0]) ? null : fields[0].Trim(),
                                                    BILL_NO = string.IsNullOrWhiteSpace(fields[1]) ? null : fields[1].Trim(),
                                                    LINE_ITEM = string.IsNullOrWhiteSpace(fields[2]) ? (int?)null : int.Parse(fields[2].Trim()),
                                                    BILL_DATE = string.IsNullOrWhiteSpace(fields[3]) ? (DateTime?)null : DateTime.ParseExact(fields[3].Trim(), "yyyyMMdd", CultureInfo.InvariantCulture),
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

                                                tempOrderList.Add(order);
                                            }
                                            else if (isTaxFile)
                                            {
                                                ImportTempTaxFile tax = new ImportTempTaxFile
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
                                                tempTaxList.Add(tax);

                                            }
                                        }
                                        catch (Exception ex)
                                        {
                                            _logger.LogError(ex, "Error processing line: {Line}", line);
                                        }
                                    }
                                }


                                var maxBillTotal = tempTotalList
                                  .Where(t =>
                                      t.BILL_STATUS != "cancelled" &&
                                      !string.IsNullOrWhiteSpace(t.BILL_NO) &&
                                      t.BILL_NO.All(char.IsDigit))
                                  .Select(t => int.Parse(t.BILL_NO))
                                  .DefaultIfEmpty(0)
                                  .Count();


                                var maxBillOrder = tempOrderList
                                 .Where(o =>
                                      o.BILL_STATUS != "cancelled" && !string.IsNullOrWhiteSpace(o.BILL_NO) && o.BILL_NO.All(char.IsDigit))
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


                                var sumTotalAmountInvat = tempTotalList
                                    .Where(t => t.BILL_STATUS != "cancelled")
                                    .Sum(t => t.TOTAL_NETAMT_INCVAT ?? 0);
                                var sumOrderAmountInvat = tempOrderList
                                    .Where(o => o.BILL_STATUS != "cancelled")
                                    .Sum(o => o.NETAMOUNT_INCVAT ?? 0);

                                var sumQtyTotalTax = tempTotalList
                                     .Where(t => t.BILL_STATUS != "cancelled" && !string.IsNullOrWhiteSpace(t.BILL_TAX_ID))
                                       .Sum(t => t.TOTAL_QTY ?? 0);

                                var sumQtyTax = tempTaxList
                                    .Where(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID))
                                    .Sum(t => t.TOTAL_QTY ?? 0);

                                var sumTotalAmountInvatTax = tempTotalList
                                    .Where(t => t.BILL_STATUS != "cancelled" && !string.IsNullOrWhiteSpace(t.BILL_TAX_ID))
                                    .Sum(t => t.TOTAL_NETAMT_INCVAT ?? 0);

                                var sumTaxNetAmount = tempTaxList
                                    .Where(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID))
                                    .Sum(t => t.TOTAL_NETAMT_INCVAT ?? 0);
                                var isTaxDataValid = (totalBillTaxCount == taxBillTaxCount) &&
                                 (sumQtyTotalTax == sumQtyTax) &&
                                 (sumTotalAmountInvatTax == sumTaxNetAmount);


                                foreach (var processedFile in bookGroup)
                                {
                                    processedFile.FILE_STATUS = (maxBillTotal == maxBillOrder &&
                                                                 sumQtyTotal == sumQtyOrder &&
                                                                 totalBillTaxCount == taxBillTaxCount &&
                                                                 sumTotalAmountInvat == sumOrderAmountInvat && isTaxDataValid)
                                                              ? "P" : "E";

                                    _context.ImportFiles.Update(processedFile);
                                 
                                    _context.ImportTempTotalFile.AddRange(tempTotalList);
                                    _context.ImportTempOrderFile.AddRange(tempOrderList);
                                    _context.ImportTempTaxFile.AddRange(tempTaxList);

                                }



                            }
                            catch (Exception ex)
                            {
                                _logger.LogError(ex, "Error processing file: {FileName}", file.FILE_NAME);
                                _context.ImportFiles.Update(file);
                            }
                        }

                    }
                    _context.SaveChanges();
                   

                    transaction.Commit();
                    var uploadedBookNumbers = files
                    .Select(f => Path.GetFileNameWithoutExtension(f.FileName))
                    .Where(name => validPrefixes.Any(p => name.StartsWith(p)))
                    .Select(name => name.Substring(validPrefixes.First(p => name.StartsWith(p)).Length)) 
                    .Distinct()
                    .ToList();

                    string bookNumbersStr = string.Join(",", uploadedBookNumbers);
                    await _logService.SaveLog("UPLOAD", $"UPLOAD BOOK NO: {bookNumbersStr}", "อัปโหลดข้อมูลสำเร็จ", empId, url, ip);

                   



                    DateTime startDate = DateTime.Now.AddMonths(-1);
                    DateTime endDate = DateTime.Now;
                    var fairs = _context.FairData
                       .Where(f => f.FAIR_START_DATE >= startDate && f.FAIR_END_DATE <= endDate)
                       .OrderByDescending(f => f.FAIR_END_DATE)
                       .Select(f => new SelectListItem
                       {
                           Value = f.FAIR_ID.ToString(),
                           Text = $"{f.FAIR_ID} - {f.FAIR_DESC} - ({f.FAIR_START_DATE:dd/MM/yyyy} - {f.FAIR_END_DATE:dd/MM/yyyy})"
                       })
                       .ToList();
                    List<FairDataDTO> fairData = GetFairData();


                    UploadFairData response = new UploadFairData
                    {
                        selectFairItems = fairs,
                        FairData = fairData


                    };

                    ViewBag.FairList = fairs;
                    return View("Index",response);


                }
                catch (Exception ex)
                {
                    string errorMesg = ex.Message;
                    transaction.Rollback();
                    _logger.LogError(ex, "Error while uploading file.");
                    return BadRequest("❌ เกิดข้อผิดพลาดในการอัปโหลดไฟล์!");
                }
                
            }
        }

        [HttpGet("GetFileStatus")]
        public JsonResult GetFileStatus()
        {
            try
            {
                var totalBookNo = _context.ImportFiles
                .Where(f => f.FLAG_DEL == "0")
                .Select(f => f.BOOK_NO.Trim().ToLower())
                .Distinct()
                .Count();


                var totalFiles = _context.ImportFiles.Count(f => f.FLAG_DEL == "0");

                var totalSuccess = _context.ImportFiles.Count(f => f.FLAG_DEL == "0" && f.FILE_STATUS == "P");

                var totalError = _context.ImportFiles.Count(f => f.FLAG_DEL == "0" && f.FILE_STATUS == "E");

                return new JsonResult(new
                {
                    success = true,
                    totalBookNo,
                    totalFiles,
                    totalSuccess,
                    totalError
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching file status");
                return new JsonResult(new
                {
                    success = false,
                    message = "เกิดข้อผิดพลาดในการดึงข้อมูลไฟล์"
                });
            }
        }



        private List<FairDataDTO> GetFairData()
        {
      
            string pattern = @"\d+";


            var tempTotalList = _context.ImportTempTotalFile
             .Where(t => t.FLAG_DEL == "0" && t.BILL_STATUS != "cancelled")
             .ToList();

            var tempOrderList = _context.ImportTempOrderFile
                .Where(o => o.FLAG_DEL == "0" && o.BILL_STATUS != "cancelled")
                .ToList();

            var tempTaxList = _context.ImportTempTaxFile
                .Where(t => t.FLAG_DEL == "0")
                .ToList();


            var employees = _context.UsersName
                        .Where(e => e.FLAG_DEL == "0")
                        .ToList();
            var customers = _dbcontext.MasCust
                 .Where(c => c.FLAG_STATUS == "A")
                 .Select(c => new { c.CUST_ID, c.CUST_NAME })
                 .ToList();
            var statementcode = _dbcontext.MasFair
            .Where(c => c.FLAG_STATUS == "A")
            .Select(c => new { c.FAIR_CODE, c.FAIR_NAME })
            .ToList();

            var fairDataTable = _context.ImportFiles

                .Where(f => f.FLAG_DEL == "0")
                .AsEnumerable()
                .GroupBy(f => Regex.Match(f.FILE_NAME, pattern).Value)
                .SelectMany(group =>
                {
                    var bookId = group.Key;


                    var totalFile = group.FirstOrDefault(f => f.FILE_NAME.Contains("TOTAL") || f.FILE_NAME.Contains("STOT"));
                    var orderFile = group.FirstOrDefault(f => f.FILE_NAME.Contains("ORDER") || f.FILE_NAME.Contains("SORD"));
                    var taxFile = group.FirstOrDefault(f => f.FILE_NAME.Contains("TAX") || f.FILE_NAME.Contains("STAX"));

                    var bookTotalList = tempTotalList
                     .Where(t => Regex.Match(t.FILE_NAME, pattern).Value == bookId && t.BILL_STATUS != "cancelled")
                     .ToList();

                    var bookOrderList = tempOrderList
                        .Where(o => Regex.Match(o.FILE_NAME, pattern).Value == bookId && o.BILL_STATUS != "cancelled")
                        .ToList();

                    var bookTaxList = tempTaxList.Where(t => Regex.Match(t.FILE_NAME, pattern).Value == bookId).ToList();

                    

                    var fileList = new List<FairDataDTO>();

                   

                    if (totalFile != null || orderFile != null || taxFile != null)
                    {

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
                            {
                                validationMessage += "❌ Total Bill ไม่ตรงกัน <br/>";
                            }
                        }
                        if (bookTotalList.Any() && bookOrderList.Any())
                        {

                            int? totalQty = bookTotalList.Sum(t => t.TOTAL_QTY ?? 0) == 0 ? (int?)null : bookTotalList.Sum(t => t.TOTAL_QTY ?? 0);
                            int? orderQty = bookOrderList.Sum(o => o.TOTAL_QTY ?? 0) == 0 ? (int?)null : bookOrderList.Sum(o => o.TOTAL_QTY ?? 0);
                            int? taxQty = bookTaxList.Sum(t => t.TOTAL_QTY ?? 0) == 0 ? (int?)null : bookTaxList.Sum(t => t.TOTAL_QTY ?? 0);

                            if (totalQty != orderQty)
                            {
                                validationMessage += "❌ Total Qty ไม่ตรงกัน <br/>";
                            }
                        }
                        if (bookTotalList.Any() && bookOrderList.Any())
                        {

                            decimal totalAmount = bookTotalList.Sum(t => t.TOTAL_NETAMT_INCVAT ?? 0);
                            decimal orderAmount = bookOrderList.Sum(o => o.NETAMOUNT_INCVAT ?? 0);
                            decimal taxAmount = bookTaxList.Sum(t => t.TOTAL_NETAMT_INCVAT ?? 0);

                            if (totalAmount != orderAmount)
                            {
                                validationMessage += "❌ Total SumAmount ไม่ตรงกัน <br/>";
                            }
                        }
                        if (bookTotalList.Any() && bookTaxList.Any())
                        {

                            int? sumQtyTotalBill = bookTotalList
                              .Where(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID))
                              .Sum(t => t.TOTAL_QTY ?? 0);

                            int? sumQtyTaxBill = bookTaxList
                                .Where(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID))
                                .Sum(t => t.TOTAL_QTY ?? 0);



                            if (sumQtyTotalBill != sumQtyTaxBill)
                            {
                                validationMessage += "❌ TotalQty BillTax ไม่ตรงกัน <br/>";
                            }
                        }
                        if (bookTotalList.Any() && bookTaxList.Any())
                        {

                            int billTotal = bookTotalList.Count(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID));
                            int billTax = bookTaxList.Count(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID));
                            if (billTotal != billTax)
                            {
                                validationMessage += "❌ Total BillTax ไม่ตรงกัน <br/>";
                            }
                        }
                        if (bookTotalList.Any() && bookTaxList.Any())
                        {

                            decimal sumAmountBillTotal = bookTotalList
                            .Where(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID))
                            .Sum(t => t.TOTAL_NETAMT_INCVAT ?? 0);
                            decimal sumAmountBillTax = bookTaxList.Sum(o => o.TOTAL_NETAMT_INCVAT ?? 0);
                            if (sumAmountBillTotal != sumAmountBillTax)
                            {
                                validationMessage += "❌ Sum Amount BillTax ไม่ตรงกัน <br/>";
                            }
                        }


                        if (string.IsNullOrEmpty(validationMessage))
                        {
                            validationMessage = "✅ ข้อมูลถูกต้อง";
                        }


                        if (totalFile != null)
                        {
                            var emp = employees.FirstOrDefault(e => e.EMP_ID == totalFile.CREATED_BY);
                            string createdByName = emp != null
                                ? $"{totalFile.CREATED_BY} - {emp.EMP_NAME} {emp.EMP_SURNAME}"
                                : totalFile.CREATED_BY; 
                            fileList.Add(new FairDataDTO
                            {
                                FILE_ID = totalFile.FILE_ID,
                                FAIR_STATEMENT_CODE = statementcode
                                .FirstOrDefault(c => c.FAIR_CODE.Trim().ToLower() == (totalFile.FAIR_STATEMENT_CODE ?? "").Trim().ToLower()) is var sc && sc != null
                                ? $"{sc.FAIR_CODE} - {sc.FAIR_NAME}"
                                : totalFile.FAIR_STATEMENT_CODE ?? "-",
                                CUSTID = customers
                                .FirstOrDefault(c => c.CUST_ID == totalFile.CUSTID) is var cust && cust != null
                                ? $"{totalFile.CUSTID} - {cust.CUST_NAME}"
                                : totalFile.CUSTID ?? "-",
                                FAIR_ID = (int)totalFile.FAIR_ID,
                                FILE_NAME = totalFile.FILE_NAME,
                                FILE_STATUS = totalFile.FILE_STATUS,
                                BOOK_ID = bookId,
                                CREATED_BY = createdByName,
                                CREATED_ON = totalFile.CREATED_ON?.Date, 
                                BILL_NO = bookTotalList.Any() ? bookTotalList.Count().ToString() : "-",
                                BILL_DATE = bookTotalList.Any(t => t.BILL_DATE.HasValue)
                                ? bookTotalList.Max(t => t.BILL_DATE)?.Date
                                : null, 
                                TOTAL_QTY = bookTotalList.Sum(t => t.TOTAL_QTY ?? 0),
                                TOTAL_AMT_INCVAT = bookTotalList 
                                .Sum(t => t.TOTAL_NETAMT_INCVAT ?? 0),
                                
                                TOTAL_AMT_EXCVAT = bookTotalList
                                .Where(t => string.IsNullOrWhiteSpace(t.BILL_TAX_ID))
                                .Sum(t => t.TOTAL_NETAMT_INCVAT ?? 0),
                                BILL_TAX_ID = bookTotalList.Count(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID)) == 0 ? "-" : bookTotalList.Count(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID)).ToString(),
                                TOTAL_QTY_BILLTAX = bookTotalList
                                .Where(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID))
                                .Sum(t => t.TOTAL_QTY ?? 0) == 0 ? (int?)null
                                    : bookTotalList
                                .Where(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID))
                                .Sum(t => t.TOTAL_QTY ?? 0),


                                TOTAL_NETAMT_INCVAT = bookTotalList
                              .Where(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID))
                              .Sum(t => t.TOTAL_AMT_INCVAT ?? 0) == 0 ? (decimal?)null : bookTotalList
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
                                FAIR_STATEMENT_CODE = string.IsNullOrEmpty(orderFile.FAIR_STATEMENT_CODE) ? "-" : orderFile.FAIR_STATEMENT_CODE,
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
                                FAIR_STATEMENT_CODE = string.IsNullOrEmpty(taxFile.FAIR_STATEMENT_CODE) ? "-" : taxFile.FAIR_STATEMENT_CODE,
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

                    }

                    return fileList;
                })
                .ToList();
            foreach (var file in fairDataTable)
            {
                var importFile = _context.ImportFiles.FirstOrDefault(f => f.FILE_ID == file.FILE_ID);
                if (importFile != null)
                {
                    importFile.TOTAL_BILL = string.IsNullOrEmpty(file.BILL_NO) || file.BILL_NO == "-" ? 0 : int.Parse(file.BILL_NO);
                    importFile.TOTAL_QTY = file.TOTAL_QTY ?? 0;
                    importFile.TOTAL_AMOUNT = file.TOTAL_AMT_INCVAT ?? 0;
                    importFile.TOTAL_AMT_EXCVAT = file.TOTAL_AMT_EXCVAT ?? 0;
                    importFile.TOTAL_BILLTAX = string.IsNullOrEmpty(file.BILL_TAX_ID) || file.BILL_TAX_ID == "-" ? 0 : int.Parse(file.BILL_TAX_ID);
                    importFile.TOTAL_QTY_BILLTAX = file.TOTAL_QTY_BILLTAX ?? 0;
                    importFile.SUM_AMT_BILLTAX = file.TOTAL_NETAMT_INCVAT ?? 0;
                    importFile.SUM_EXCAMT_BILLTAX = file.TOTAL_NETAMT_EXCVAT ?? 0;
                    importFile.BILL_DATE = file.BILL_DATE?.Date;
                    
                }
            }
            _context.SaveChanges();

            return fairDataTable;
        }

        public IActionResult GetFileDetail(int fileId)
        {
            try
            {
                var file = _context.ImportFiles.FirstOrDefault(f => f.FILE_ID == fileId);

                if (file == null)
                {
                    return NotFound("File not found.");
                }


                var model = new UploadFairData();
                model.FileName = file.FILE_NAME; 

                if (file.FILE_NAME.StartsWith("TOTAL") || file.FILE_NAME.StartsWith("STOT"))
                {
                    model.ImportTempTotalFile = _context.ImportTempTotalFile
                        .Where(f => f.FILE_ID == fileId)
                        .ToList();
                }
                else if (file.FILE_NAME.StartsWith("ORDER") || file.FILE_NAME.StartsWith("SORD"))
                {
                    model.ImportTempOrderFile = _context.ImportTempOrderFile
                        .Where(f => f.FILE_ID == fileId)
                        .ToList();
                }
                else if (file.FILE_NAME.StartsWith("TAX") || file.FILE_NAME.StartsWith("STAX"))
                {
                    model.ImportTempTaxFile = _context.ImportTempTaxFile
                        .Where(f => f.FILE_ID == fileId)
                        .ToList();
                }

                return PartialView("FileDetailTable", model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading file details");
                return StatusCode(500, "Internal server error");
            }
        }




        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string bookno)
        {

            string empId = HttpContext.Session.GetString("EMP_ID") ?? "Unknown";
            string url = HttpContext.Request.Path;
            string ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            try
            {

                var files = _context.ImportFiles
                                    .Where(f => f.BOOK_NO == bookno && f.FILE_STATUS == "E" && f.FLAG_DEL != "1")
                                    .ToList();

                if (files.Any())
                {

                    using (var transaction = _context.Database.BeginTransaction())
                        try
                        {
                            string deleteImportFilesSql = @"
                        DELETE FROM FCM_TEMP_FILES 
                        WHERE BOOK_NO = {0} AND FILE_STATUS = 'E' AND FLAG_DEL != '1'";
                            _context.Database.ExecuteSqlRaw(deleteImportFilesSql, bookno);


                            string deleteTotalFilesSql = @"
                        DELETE FROM FCM_TEMP_TOTAL_FILES 
                        WHERE BOOK_NO = {0} AND FLAG_DEL != '1'";
                            _context.Database.ExecuteSqlRaw(deleteTotalFilesSql, bookno);

                            string deleteOrderFilesSql = @"
                        DELETE FROM FCM_TEMP_ORDER_FILES 
                        WHERE BOOK_NO = {0} AND FLAG_DEL != '1'";
                            _context.Database.ExecuteSqlRaw(deleteOrderFilesSql, bookno);


                            string deleteTaxFilesSql = @"
                        DELETE FROM FCM_TEMP_TAX_FILES 
                        WHERE BOOK_NO = {0} AND FLAG_DEL != '1'";
                            _context.Database.ExecuteSqlRaw(deleteTaxFilesSql, bookno);


                            transaction.Commit();
                            ViewBag.DeleteSuccess = "Delete Success!";
                            await _logService.SaveLog("DELETE", $"DELETE BOOKNO: {bookno}", "ลบข้อมูลสำเร็จ", empId, url, ip);
                            ViewBag.ShowUploadButton = true;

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
                        }
                        catch (Exception ex)
                        {
                            transaction.Rollback();
                            TempData["ErrorMessage"] = "เกิดข้อผิดพลาด: " + ex.Message;
                        }
                }

                else
                {

                    TempData["ErrorMessage"] = "ไม่พบไฟล์หรือไม่สามารถลบได้";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "เกิดข้อผิดพลาด: " + ex.Message;
            }




            DateTime startDate = DateTime.Now.AddMonths(-1);
            DateTime endDate = DateTime.Now;


            var fairs = _context.FairData
                .Where(f => f.FAIR_START_DATE >= startDate && f.FAIR_END_DATE <= endDate)
                .OrderByDescending(f => f.FAIR_END_DATE)
                .Select(f => new SelectListItem
                {
                    Value = f.FAIR_ID.ToString(),
                    Text = $"{f.FAIR_ID} - {f.FAIR_DESC} - ({f.FAIR_START_DATE:dd/MM/yyyy} - {f.FAIR_END_DATE:dd/MM/yyyy})"
                })
                .ToList();

            List<FairDataDTO> fairData = GetFairData();

            UploadFairData respData = new UploadFairData
            {
                selectFairItems = fairs,
                FairData = fairData
            };

            ViewBag.FairList = fairs;
            ViewBag.ShowModal = true;

            return View("Index", respData);
        }


        [HttpPost("Save")]
        public async Task<IActionResult> Save()
        {
            string warningMessage = "";
            bool showUploadButton = true;
            string empId = HttpContext.Session.GetString("EMP_ID") ?? "Unknown";
            string url = HttpContext.Request.Path;
            string ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            using (var transaction = _context.Database.BeginTransaction())
            {
                try
                {

                    var tempFiles = _context.ImportFiles.Where(f => f.FLAG_DEL != "1").ToList();
                    var tempTotalFiles = _context.ImportTempTotalFile.Where(f => f.FLAG_DEL != "1").ToList();
                    var tempOrderFiles = _context.ImportTempOrderFile.Where(f => f.FLAG_DEL != "1").ToList();
                    var tempTaxFiles = _context.ImportTempTaxFile.Where(f => f.FLAG_DEL != "1").ToList();


                    int tempFilesCountBefore = tempFiles.Count;
                    int tempTotalFilesCountBefore = tempTotalFiles.Count;
                    int tempOrderFilesCountBefore = tempOrderFiles.Count;
                    int tempTaxFilesCountBefore = tempTaxFiles.Count;

                    int uploadFilesCountBefore = _context.UploadsFile.Count();
                    int totalFilesCountBefore = _context.ImportTotalFile.Count();
                    int orderFilesCountBefore = _context.ImportOrderFile.Count();
                    int taxFilesCountBefore = _context.ImportTaxFile.Count();

                    if (!tempFiles.Any() && !tempTotalFiles.Any() && !tempOrderFiles.Any() && !tempTaxFiles.Any())
                    {
                        TempData["Message"] = "No data available to save.";
                        return RedirectToAction("Index");
                    }



                    string insertUploadsFileSql = @"
                INSERT INTO FCM_FILES (FILE_ID, FILE_NAME, CREATED_BY, NUM_SHEET, FILE_STATUS, CREATED_ON, FILE_PATH, FAIR_ID, 
                                        TOTAL_BILL, TOTAL_QTY, TOTAL_AMOUNT,BILL_DATE, TOTAL_BILLTAX, SUM_AMT_BILLTAX, FLAG_DEL, 
                                        FAIR_STATEMENT_CODE,TOTAL_QTY_BILLTAX, FAIR_HEAD_TYPE, STEP_ID,BOOK_NO,TOTAL_AMT_EXCVAT,CUSTID,SUM_EXCAMT_BILLTAX)
                SELECT FILE_ID, FILE_NAME, CREATED_BY, NUM_SHEET, FILE_STATUS, CREATED_ON, FILE_PATH, FAIR_ID, 
                       TOTAL_BILL, TOTAL_QTY, TOTAL_AMOUNT,BILL_DATE, TOTAL_BILLTAX, SUM_AMT_BILLTAX, FLAG_DEL, FAIR_STATEMENT_CODE,TOTAL_QTY_BILLTAX, 
                       FAIR_HEAD_TYPE, STEP_ID ,BOOK_NO,TOTAL_AMT_EXCVAT ,CUSTID,SUM_EXCAMT_BILLTAX 
                FROM FCM_TEMP_FILES
                WHERE FLAG_DEL != '1'";
                
                

                    _context.Database.ExecuteSqlRaw(insertUploadsFileSql);


                    string insertTotalFileSql = @"
                INSERT INTO FCM_ORDER_HEAD (BOOK_NO, BILL_NO, BILL_DATE, TOTAL_QTY, TOTAL_AMT_INCVAT, TOTAL_NETAMT_INCVAT, 
                                            CUST_PAY_AMT, CASHSHIRE_NAME, PAYMENT_TYPE, CREDITCARD_NO, COMPANY, EMP_ID, 
                                            BILL_TAX_ID, BILL_STATUS, FLAG_DEL, FILE_ID,FILE_NAME)
                SELECT BOOK_NO, BILL_NO, BILL_DATE, TOTAL_QTY, TOTAL_AMT_INCVAT, TOTAL_NETAMT_INCVAT, CUST_PAY_AMT, CASHSHIRE_NAME, 
                       PAYMENT_TYPE, CREDITCARD_NO, COMPANY, EMP_ID, BILL_TAX_ID, BILL_STATUS, FLAG_DEL, FILE_ID,FILE_NAME
                FROM FCM_TEMP_TOTAL_FILES
                WHERE FLAG_DEL != '1'
                ORDER BY TRY_CAST(BOOK_NO AS INT), TRY_CAST(BILL_NO AS INT);";
               

                    _context.Database.ExecuteSqlRaw(insertTotalFileSql);


                    string insertOrderFileSql = @"
                INSERT INTO FCM_ORDER_DETAIL (BOOK_NO, BILL_NO, LINE_ITEM, BILL_DATE, TOTAL_QTY, ITEM_SKU, PRICE_BEF_DIS_INCVAT, 
                                            NETPRICE_INCVAT, AMOUNT_INVAT, DISCOUNT, NETAMOUNT_INCVAT, EMP_ID, DOCUMENT, 
                                            BILL_STATUS, FLAG_DEL, FILE_ID,FILE_NAME)
                SELECT BOOK_NO, BILL_NO, LINE_ITEM, BILL_DATE, TOTAL_QTY, ITEM_SKU, PRICE_BEF_DIS_INCVAT, NETPRICE_INCVAT, 
                       AMOUNT_INVAT, DISCOUNT, NETAMOUNT_INCVAT, EMP_ID, DOCUMENT, BILL_STATUS, FLAG_DEL, FILE_ID,FILE_NAME
                FROM FCM_TEMP_ORDER_FILES
                WHERE FLAG_DEL != '1'
                ORDER BY TRY_CAST(BOOK_NO AS INT), TRY_CAST(BILL_NO AS INT);";
               

                    _context.Database.ExecuteSqlRaw(insertOrderFileSql);


                    string insertTaxFileSql = @"
                INSERT INTO FCM_ORDER_TAX (BOOK_NO, BILL_NO, BILL_DATE, BILL_TAX_ID, CUSTOMER_ID_CARD, EMP_ID, 
                                           TOTAL_NETAMT_INCVAT, VAT_AMT, TOTAL_NETAMT_EXCVAT, TOTAL_QTY, CUST_TEL, 
                                           CUST_NAME, CUST_ADDR, CUST_POST, FLAG_DEL, FILE_ID,FILE_NAME)
                SELECT BOOK_NO, BILL_NO, BILL_DATE, BILL_TAX_ID, CUSTOMER_ID_CARD, EMP_ID, TOTAL_NETAMT_INCVAT, VAT_AMT, 
                       TOTAL_NETAMT_EXCVAT, TOTAL_QTY, CUST_TEL, CUST_NAME, CUST_ADDR, CUST_POST, FLAG_DEL, FILE_ID,FILE_NAME
                FROM FCM_TEMP_TAX_FILES
                WHERE FLAG_DEL != '1'
                ORDER BY TRY_CAST(BOOK_NO AS INT), TRY_CAST(BILL_NO AS INT)";
              

                    _context.Database.ExecuteSqlRaw(insertTaxFileSql);


                    string deleteTempFilesSql = "DELETE FROM FCM_TEMP_FILES WHERE FLAG_DEL != '1'";
                    _context.Database.ExecuteSqlRaw(deleteTempFilesSql);


                    string deleteTempTotalFilesSql = "DELETE FROM FCM_TEMP_TOTAL_FILES WHERE FLAG_DEL != '1'";
                    _context.Database.ExecuteSqlRaw(deleteTempTotalFilesSql);


                    string deleteTempOrderFilesSql = "DELETE FROM FCM_TEMP_ORDER_FILES WHERE FLAG_DEL != '1'";
                    _context.Database.ExecuteSqlRaw(deleteTempOrderFilesSql);

                    string deleteTempTaxFilesSql = "DELETE FROM FCM_TEMP_TAX_FILES WHERE FLAG_DEL != '1'";
                    _context.Database.ExecuteSqlRaw(deleteTempTaxFilesSql);

                    _context.SaveChanges();



                    int uploadFilesCountAfter = _context.UploadsFile.Count();
                    int totalFilesCountAfter = _context.ImportTotalFile.Count();
                    int orderFilesCountAfter = _context.ImportOrderFile.Count();
                    int taxFilesCountAfter = _context.ImportTaxFile.Count();



                    int insertedUploadFilesCount = uploadFilesCountAfter - uploadFilesCountBefore;
                    int insertedTotalFilesCount = totalFilesCountAfter - totalFilesCountBefore;
                    int insertedOrderFilesCount = orderFilesCountAfter - orderFilesCountBefore;
                    int insertedTaxFilesCount = taxFilesCountAfter - taxFilesCountBefore;


                    if (insertedUploadFilesCount != tempFiles.Count ||
                        insertedTotalFilesCount != tempTotalFiles.Count ||
                        insertedOrderFilesCount != tempOrderFiles.Count ||
                        insertedTaxFilesCount != tempTaxFiles.Count)
                    {
                      

                        transaction.Rollback();
                        string mismatchSummary = "";

                        if (insertedUploadFilesCount != tempFiles.Count)
                            mismatchSummary += "<p style='color: red; font-size: 18px;'>❌ จำนวนแถว FCM_TEMPFILES ไม่ตรงกับ FCM_FILES</p>";
                        if (insertedTotalFilesCount != tempTotalFiles.Count)
                            mismatchSummary += "<p style='color: red; font-size: 18px;'>❌ จำนวนแถว ORDER_HEAD_TEMP ไม่ตรงกับ ORDER_HEAD</p>";
                        if (insertedOrderFilesCount != tempOrderFiles.Count)
                            mismatchSummary += "<p style='color: red; font-size: 18px;'>❌ จำนวนแถว ORDER_DETAIL_TEMP ไม่ตรงกับ ORDER_DETAIL</p>";
                        if (insertedTaxFilesCount != tempTaxFiles.Count)
                            mismatchSummary += "<p style='color: red; font-size: 18px;'>❌ จำนวนแถว ORDER_TAX_TEMP ไม่ตรงกับ ORDER_TAX</p>";

                      
                        if (!string.IsNullOrEmpty(mismatchSummary))
                        {
                            mismatchSummary += "<p style='color: red; font-size: 18px; font-weight: bold;'>‼️ ไม่สามารถบันทึกข้อมูลได้ กรุณาตรวจสอบอีกครั้ง</p>";
                        }

                        string message = $@"
                            <strong style='font-size: 22px; display: block; margin-bottom: 5px;'>Record TempFiles:</strong>
                            <p style='font-size: 20px; margin: 2px 0;'>FCM_TEMPFILES: <span>{tempFiles.Count}</span></p>
                            <p style='font-size: 20px; margin: 2px 0;'>ORDER_HEAD_TEMP: <span>{tempTotalFiles.Count}</span></p>
                            <p style='font-size: 20px; margin: 2px 0;'>ORDER_DETAIL_TEMP: <span>{tempOrderFiles.Count}</span></p>
                            <p style='font-size: 20px; margin: 2px 0;'>ORDER_TAX_TEMP: <span>{tempTaxFiles.Count}</span></p>

                            <strong style='font-size: 22px; display: block; margin-top: 10px; margin-bottom: 5px;'>Record Files:</strong>
                            <p style='font-size: 20px; margin: 2px 0;'>FCM_FILES: <span>{insertedUploadFilesCount}</span></p>
                            <p style='font-size: 20px; margin: 2px 0;'>ORDER_HEAD: <span>{insertedTotalFilesCount}</span></p>
                            <p style='font-size: 20px; margin: 2px 0;'>ORDER_DETAIL: <span>{insertedOrderFilesCount}</span></p>
                            <p style='font-size: 20px; margin: 2px 0;'>ORDER_TAX: <span>{insertedTaxFilesCount}</span></p>

                            {mismatchSummary}
                            ";


                        TempData["warningMessage"] = message;
                        TempData["ShowUploadButton"] = true;
                        TempData["warningModal"] = true; 
                        return RedirectToAction("Index");
                    }


                    var bookBillKeys = tempOrderFiles
                          .Select(t => $"{t.BOOK_NO}::{t.BILL_NO}")
                          .OrderBy(x => x.Split("::")[0]) 
                          .ThenBy(x => x.Split("::")[1])  
                          .ToList();


                    var orderDetails = _context.ImportOrderFile
                        .Where(o => o.FLAG_DEL != "1" && o.BILL_STATUS != "cancelled")
                        .AsEnumerable()
                        .Where(o => bookBillKeys.Contains($"{o.BOOK_NO}::{o.BILL_NO}"))
                        .ToList();

                    var groupedOrders = orderDetails
                        .GroupBy(o => new { o.BOOK_NO, o.BILL_NO })
                        .ToList();

                    List<ImportTempOrderItem> allTempItems = new List<ImportTempOrderItem>();

                    foreach (var group in groupedOrders)
                    {
                        List<ImportTempOrderItem> tempItems = new List<ImportTempOrderItem>();
                        int lineItemCounter = 10;

                        foreach (var item in group)
                        {
                            for (int i = 0; i < item.TOTAL_QTY; i++)
                            {
                                decimal priceBefDisIncVat = item.PRICE_BEF_DIS_INCVAT;
                                decimal priceBefDisExcVat = Math.Round((priceBefDisIncVat * 100) / 107, 2);
                                decimal netPriceIncVat = item.NETPRICE_INCVAT;
                                //decimal netPriceExcVat = Math.Round((netPriceIncVat * 100) / 107, 2);
                                //decimal vatPerItem = netPriceIncVat - netPriceExcVat;
                                decimal vatPerItem = Math.Round((item.NETPRICE_INCVAT * 7) / 107, 2);
                                decimal netPriceExcVat = netPriceIncVat - vatPerItem;

                                var tempItem = new ImportTempOrderItem
                                {
                                    ORD_DETAIL_ID = item.ORD_DETAIL_ID,
                                    BOOK_NO = item.BOOK_NO,
                                    BILL_NO = item.BILL_NO,
                                    LINE_ITEM = lineItemCounter,
                                    QTY = 1,
                                    PRICE_BEF_DIS_INCVAT = priceBefDisIncVat,
                                    PRICE_BEF_DIS_EXCVAT = priceBefDisExcVat,
                                    NET_PRICE_INCVAT = netPriceIncVat,
                                    NET_PRICE_EXCVAT = netPriceExcVat,
                                    VAT_AMT = vatPerItem,
                                    ADJUST_VAT = 0,
                                    NEW_ADJUST_VAT = 0,
                                    NEW_VAT_AMT = 0,
                                    NEW_NET_PRICE_EXCVAT = 0
                                };

                                tempItems.Add(tempItem);
                                lineItemCounter += 10;
                            }
                        }

                        allTempItems.AddRange(tempItems);
                    }

                    _context.ImportTempOrderItem.AddRange(allTempItems);
                    _context.SaveChanges();

                    var orderItems = allTempItems;
                    var groupedItems = orderItems
    .GroupBy(o => new { o.BOOK_NO, o.BILL_NO })
    .ToList();

                    List<string> errorMessages = new List<string>();
                    List<ImportTempOrderItem> validTempItems = new List<ImportTempOrderItem>();

                    foreach (var group in groupedItems)
                    {
                        var sumVatLineItems = group.Sum(a => a.VAT_AMT);
                        decimal totalNetPriceIncVat = group.Sum(o => o.NET_PRICE_INCVAT);
                        //decimal totalNetPriceExcVat = Math.Round(totalNetPriceIncVat * 100 / 107, 2);
                        //decimal sumVatBill = totalNetPriceIncVat - totalNetPriceExcVat;
                        decimal sumVatBill = Math.Round(totalNetPriceIncVat * 7 / 107, 2);
                        decimal totalNetPriceExcVat = totalNetPriceIncVat - sumVatBill;
                        decimal diff = sumVatBill - sumVatLineItems;

                        var firstNonFreeItem = group.FirstOrDefault(a => a.NET_PRICE_EXCVAT > 0);

                        if (firstNonFreeItem != null)
                        {
                            if (diff != 0)
                            {
                                if (diff > 0.1m)
                                {
                                    errorMessages.Add(
                                        $"BOOK_NO: {firstNonFreeItem.BOOK_NO}, BILL_NO: {firstNonFreeItem.BILL_NO}<br>" +
                                        $"<span style='color: orange;'>มีค่า ADJUST_VAT = {diff:F2}</span><br>" +
                                        $"<span style='color: orange;'>ค่า ADJUST_VAT ไม่ควรมากกว่า 0.10 กรุณาตรวจสอบใหม่</span>");
                                }

                                firstNonFreeItem.ADJUST_VAT = diff;
                                firstNonFreeItem.NEW_ADJUST_VAT = -diff;
                                firstNonFreeItem.NEW_VAT_AMT = firstNonFreeItem.VAT_AMT + diff;
                                firstNonFreeItem.NEW_NET_PRICE_EXCVAT = firstNonFreeItem.NET_PRICE_EXCVAT - diff;
                            }
                            else
                            {
                                firstNonFreeItem.NEW_VAT_AMT = firstNonFreeItem.VAT_AMT;
                                firstNonFreeItem.NEW_NET_PRICE_EXCVAT = firstNonFreeItem.NET_PRICE_EXCVAT;
                            }

                           
                            foreach (var item in group)
                            {
                                if (item != firstNonFreeItem)
                                {
                                    item.NEW_NET_PRICE_EXCVAT = item.NET_PRICE_EXCVAT;
                                    item.NEW_VAT_AMT = item.VAT_AMT;
                                }
                            }
                        }

                        validTempItems.AddRange(group);
                    }


                    _context.SaveChanges();

                    var tempOrderItems = validTempItems;


                    foreach (var item in tempOrderItems)
                    {
                        var orderItem = new ImportOrderItem
                        {
                            ORDER_ITEM_ID = item.ORDER_ITEM_ID,
                            BOOK_NO = item.BOOK_NO,
                            BILL_NO = item.BILL_NO,
                            LINE_ITEM = item.LINE_ITEM,
                            QTY = item.QTY,
                            PRICE_BEF_DIS_INCVAT = item.PRICE_BEF_DIS_INCVAT,
                            PRICE_BEF_DIS_EXCVAT = item.PRICE_BEF_DIS_EXCVAT,
                            NET_PRICE_INCVAT = item.NET_PRICE_INCVAT,
                            NET_PRICE_EXCVAT = item.NET_PRICE_EXCVAT,
                            VAT_AMT = item.VAT_AMT,
                            ADJUST_VAT = item.ADJUST_VAT,
                            NEW_ADJUST_VAT = item.NEW_ADJUST_VAT,
                            NEW_VAT_AMT = item.NEW_VAT_AMT,
                            NEW_NET_PRICE_EXCVAT = item.NEW_NET_PRICE_EXCVAT,
                            ORD_DETAIL_ID = item.ORD_DETAIL_ID,
                        };

                        _context.ImportOrderItem.Add(orderItem);
                    }

                    _context.SaveChanges();

                    _context.ImportTempOrderItem.RemoveRange(tempOrderItems);
                    _context.SaveChanges();

                    if (errorMessages.Any())
                    {
                        var fullMessage = string.Join("<br>", errorMessages);
                        string message = $@"
        <div style='margin-top: 10px; font-size: 16px;'>
            {fullMessage}
        </div>";

                        TempData["warningMessage"] = message;
                        TempData["ShowUploadButton"] = true;
                        TempData["warningModal"] = true;
                      
                    }

                    transaction.Commit();
                    await _logService.SaveLog("SAVE", $"SAVE FILES: {tempFiles}", "บันทึกข้อมูลสำเร็จ", empId, url, ip);

                    string subFolder1 = "TWC";
                    string subFolder2 = "SRP";


                    string uploadsPath1 = Path.Combine(_env.WebRootPath, "uploads", subFolder1);
                    string uploadsPath2 = Path.Combine(_env.WebRootPath, "uploads", subFolder2);


                    if (Directory.Exists(uploadsPath1))
                    {
                        foreach (var file in Directory.GetFiles(uploadsPath1))
                        {
                            string fileName = Path.GetFileName(file);
                            if (tempFiles.Any(f => f.FILE_NAME == fileName))
                            {
                                System.IO.File.Delete(file);
                            }
                        }
                    }


                    if (Directory.Exists(uploadsPath2))
                    {
                        foreach (var file in Directory.GetFiles(uploadsPath2))
                        {
                            string fileName = Path.GetFileName(file);
                            if (tempFiles.Any(f => f.FILE_NAME == fileName))
                            {
                                System.IO.File.Delete(file);
                            }
                        }
                    }



                    ViewBag.TempFilesCountBefore = tempFilesCountBefore;
                    ViewBag.TempFilesCountAfter = insertedUploadFilesCount;
                    ViewBag.TempTotalFilesCountBefore = tempTotalFilesCountBefore;
                    ViewBag.TempTotalFilesCountAfter = insertedTotalFilesCount;
                    ViewBag.TempOrderFilesCountBefore = tempOrderFilesCountBefore;
                    ViewBag.TempOrderFilesCountAfter = insertedOrderFilesCount;
                    ViewBag.TempTaxFilesCountBefore = tempTaxFilesCountBefore;
                    ViewBag.TempTaxFilesCountAfter = insertedTaxFilesCount;

                    ViewBag.SaveSuccess = "Save Success!";
                    ViewBag.ShowUploadButton = true;

                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    
                }
            }

            DateTime startDate = DateTime.Now.AddMonths(-1);
            DateTime endDate = DateTime.Now;


            var fairs = _context.FairData
                .Where(f => f.FAIR_START_DATE >= startDate && f.FAIR_END_DATE <= endDate)
                .OrderByDescending(f => f.FAIR_END_DATE)
                .Select(f => new SelectListItem
                {
                    Value = f.FAIR_ID.ToString(),
                    Text = $"{f.FAIR_ID} - {f.FAIR_DESC} - ({f.FAIR_START_DATE:dd/MM/yyyy} - {f.FAIR_END_DATE:dd/MM/yyyy})"
                })
                .ToList();

            List<FairDataDTO> fairData = GetFairData();

            UploadFairData respData = new UploadFairData
            {
                selectFairItems = fairs,
                FairData = fairData
            };

            ViewBag.FairList = fairs;
            ViewBag.ShowModal = true;

            return View("Index", respData);
        }



    }

}

