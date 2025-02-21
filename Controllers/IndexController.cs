using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using FairControlManagement.DTO;
using FairControlManagement.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using static System.Net.Mime.MediaTypeNames;
using static FairControlManagement.Models.ImportTempOrderFile;

namespace FairControlManagement.Controllers
{

    public class IndexController : Controller
    {
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<IndexController> _logger;
        private readonly fairdatabaseContext _context;

        public IndexController(ILogger<IndexController> logger, fairdatabaseContext context, IWebHostEnvironment env)
        {
            _env = env;
            _logger = logger;
            _context = context;
        }

        public IActionResult Import()
        {
            // โหลด FairData ทั้งหมดเมื่อเปิดหน้าเว็บ
            var fairs = _context.FairData
                .OrderBy(f => f.FAIR_ID)
                .Select(f => new SelectListItem
                {
                    Value = f.FAIR_ID.ToString(),
                    Text = $"{f.FAIR_ID} - {f.FAIR_DESC} - {f.FAIR_START_DATE:yyyy-MM-dd} - {f.FAIR_END_DATE:yyyy-MM-dd}"
                })
                .ToList();
           List<FairDataDTO> fairData = GetFairData();
           
            List<SelectListItem> list = new List<SelectListItem>();
            UploadFairData response = new UploadFairData
            {
                selectFairItems = fairs,
                FairData = fairData
            };
            ViewBag.FairList = fairs;
                

            return View(response);
   
        }
        [HttpGet]
        public IActionResult Search(DateTime? startDate = null, DateTime? endDate = null, string fairDesc = "")
        {
            // ดึงข้อมูลทั้งหมดของ FairData
            var fairsQuery = _context.FairData.AsQueryable();

            // ถ้าผู้ใช้เลือกวันที่ ให้กรองตามช่วงวันที่
            if (startDate.HasValue && endDate.HasValue)
            {
                fairsQuery = fairsQuery
                    .Where(f => f.FAIR_START_DATE >= startDate.Value && f.FAIR_END_DATE <= endDate.Value);
            }

            // ดึงข้อมูลทั้งหมดมาแสดงก่อน
            var fairs = fairsQuery
                .OrderBy(f => f.FAIR_ID)
                .Select(f => new SelectListItem
                {
                    Value = f.FAIR_ID.ToString(),
                    Text = $"{f.FAIR_ID} - {f.FAIR_DESC} - {f.FAIR_START_DATE:yyyy-MM-dd} - {f.FAIR_END_DATE:yyyy-MM-dd}"
                })
                .ToList();

            // ถ้าผู้ใช้กรอก fairDesc ให้กรองข้อมูลอีกครั้ง
            if (!string.IsNullOrEmpty(fairDesc))
            {
                fairs = fairs.Where(f => f.Text.Contains(fairDesc)).ToList();
            }
           

            List<SelectListItem> list = new List<SelectListItem>();
            List<FairDataDTO> fairData = GetFairData();
            UploadFairData response = new UploadFairData
            {
                selectFairItems = fairs,
                FairData = fairData
            };

            // ส่งค่าไปยัง View
            ViewBag.FairList = fairs;
            ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
            ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");
            ViewBag.SelectedFairDesc = fairDesc;  // เก็บค่า fairDesc ที่เลือก
  
            return View("Import", response);
        }



        [HttpPost("Import")]
        public IActionResult Import([FromForm] UploadFairData data)
        {

            if (data.SelectFairId == null || data.SelectFairId == 0)
            {
                // Return a response with an error message if SelectFairId is not selected
                return Json(new { success = false, message = "❌ กรุณาเลือกงานแฟร์ที่ต้องการ" });
            }
            List<IFormFile> files = data.files;
            
            if (files == null || files.Count == 0)
            {
                UploadFairData respData = new UploadFairData()
                {
                    responsemessage = new Responsemessage() { success = false, message = "กรุณาเลือกไฟล์ก่อนอัปโหลด" },
                    FairData = data.FairData
                };
                return View(respData);
            }

            string uploadsPath = Path.Combine(_env.WebRootPath, "uploads");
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
                    string[] allowedExtensions = { ".fo", ".txt" };
                    string pattern = @"^(TOTAL|TAX|ORDER)(\d+)\.";

                    var existingFileNames = _context.ImportFiles.Select(f => f.FILE_NAME).ToList();

                    foreach (var file in files)
                    {
                        string fileName = Path.GetFileName(file.FileName);
                        string fileExtension = Path.GetExtension(fileName).ToLower();
                        bool isValidName = System.Text.RegularExpressions.Regex.IsMatch(fileName, pattern);

                        // ตรวจสอบชื่อไฟล์และนามสกุล
                        if (!allowedExtensions.Contains(fileExtension) || !isValidName)
                        {
                            invalidFiles.Add(fileName); // ไฟล์ไม่ตรงตามเงื่อนไข
                            continue;
                        }

                        // ตรวจสอบไฟล์ซ้ำ
                        string filePath = Path.Combine(uploadsPath, fileName);
                        if (existingFileNames.Contains(fileName) || System.IO.File.Exists(filePath))
                        {
                            invalidFiles.Add(fileName + " ❌ (ไฟล์นี้เคยอัปโหลดแล้ว)");
                            continue;
                        }

                        // นำข้อมูล BookID และ FileType มาจัดการ
                        var match = System.Text.RegularExpressions.Regex.Match(fileName, pattern);
                        if (match.Success)
                        {
                            string fileType = match.Groups[1].Value; // TOTAL, TAX, ORDER
                            string bookId = match.Groups[2].Value;

                            if (!bookIdFiles.ContainsKey(bookId))
                            {
                                bookIdFiles[bookId] = new HashSet<string>();
                            }

                            bookIdFiles[bookId].Add(fileType);
                        }
                    }

                    // ตรวจสอบ BookID ที่ไฟล์ครบ 3 ประเภท
                    HashSet<string> completeBookIds = new HashSet<string>();
                    List<string> missingFiles = new List<string>();
                    foreach (var bookId in bookIdFiles.Keys)
                    {
                        if (bookIdFiles[bookId].SetEquals(new HashSet<string> { "TOTAL", "TAX", "ORDER" }))
                        {
                            completeBookIds.Add(bookId); // ✅ BookID ที่ไฟล์ครบ
                        }
                        else
                        {
                            missingFiles.Add($"BookID {bookId} ขาดไฟล์บางประเภท");
                        }
                    }

                    // กรองเฉพาะไฟล์ของ BookID ที่ครบ
                    var validFiles = files.Where(file =>
                    {
                        var match = System.Text.RegularExpressions.Regex.Match(file.FileName, pattern);
                        if (match.Success)
                        {
                            string bookId = match.Groups[2].Value;
                            return completeBookIds.Contains(bookId); // ✅ ไฟล์ของ BookID ที่ครบ
                        }
                        return false;
                    }).ToList();

                    // อัปโหลดไฟล์ที่ถูกต้อง
                    foreach (var file in validFiles)
                    {
                        string filePath = Path.Combine(uploadsPath, file.FileName);
                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            file.CopyTo(stream);
                        }

                        // บันทึกข้อมูลไฟล์ลงในฐานข้อมูล
                        importedFiles.Add(new ImportFile
                        {
                            FILE_NAME = file.FileName,
                            CREATED_BY = "96127",
                            FILE_STATUS = "U",
                            FILE_PATH = "/uploads/" + file.FileName,
                            FAIR_ID = data.SelectFairId,
                            FLAG_DEL = "0"
                        });
                    }

                    if (importedFiles.Count == 0)
                    {
                        return View(new UploadFairData()
                        {
                            FairData = data.FairData,
                            responsemessage = new Responsemessage()
                            {
                                success = false,
                                message = "❌ ไม่มีไฟล์ใดที่สามารถอัปโหลดได้"
                            }
                        });
                    }

                    // บันทึกไฟล์ที่อัปโหลดลงฐานข้อมูล
                    _context.ImportFiles.AddRange(importedFiles);
                    _context.SaveChanges();


                    var filesToProcess = _context.ImportFiles.Where(f => f.FILE_STATUS == "U").ToList();

                    if (!filesToProcess.Any())
                    {
                        return BadRequest(new { success = false, message = "ไม่มีไฟล์ที่รอการประมวลผล" });
                    }

                    List<ImportTempTotalFile> tempTotalList = new();
                    List<ImportTempOrderFile> tempOrderList = new();
                    List<ImportTempTaxFile> tempTaxList = new();

                    foreach (var file in filesToProcess)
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
                                        Console.WriteLine($"Field 0: {fields[0]}"); // เช็คค่าแต่ละคอลัมน์

                                        if (fields.Length < 14) continue; // ข้อมูลไม่ครบข้ามไป

                                        if (fileName.StartsWith("TOTAL"))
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
                                                BILL_STATUS = string.IsNullOrWhiteSpace(fields[13]) ? null : fields[13].Trim()
                                            };

                                            tempTotalList.Add(total);
                                        }
                                        else if (fileName.StartsWith("ORDER"))
                                        {
                                            ImportTempOrderFile order = new ImportTempOrderFile
                                            {
                                                BOOK_NO = string.IsNullOrWhiteSpace(fields[0]) ? null : fields[0].Trim(),
                                                BILL_NO = string.IsNullOrWhiteSpace(fields[1]) ? null : fields[1].Trim(),
                                                LINE_ITEM = string.IsNullOrWhiteSpace(fields[2]) ? (int?)null : int.Parse(fields[2].Trim()),
                                                BILL_DATE = string.IsNullOrWhiteSpace(fields[3]) ? (DateTime?)null : DateTime.ParseExact(fields[3].Trim(), "yyyyMMdd", CultureInfo.InvariantCulture),
                                                TOTAL_QTY = string.IsNullOrWhiteSpace(fields[4]) ? (int?)null : int.Parse(fields[4].Trim()),
                                                ITEM_SKU = string.IsNullOrWhiteSpace(fields[5]) ? null : fields[5].Trim(),
                                                NETPRICE_EXCVAT = string.IsNullOrWhiteSpace(fields[6]) ? (decimal?)null : decimal.Parse(fields[6].Trim()),
                                                NETPRICE_INCVAT = string.IsNullOrWhiteSpace(fields[7]) ? (decimal?)null : decimal.Parse(fields[7].Trim()),
                                                AMOUNT_INVAT = string.IsNullOrWhiteSpace(fields[8]) ? (decimal?)null : decimal.Parse(fields[8].Trim()),
                                                DISCOUNT = string.IsNullOrWhiteSpace(fields[9]) ? (decimal?)null : decimal.Parse(fields[9].Trim()),
                                                NETAMOUNT_INCVAT = string.IsNullOrWhiteSpace(fields[10]) ? (decimal?)null : decimal.Parse(fields[10].Trim()),
                                                EMP_ID = string.IsNullOrWhiteSpace(fields[11]) ? null : fields[11].Trim(),
                                                DOCUMENT = string.IsNullOrWhiteSpace(fields[12]) ? null : fields[12].Trim(),
                                                BILL_STATUS = string.IsNullOrWhiteSpace(fields[13]) ? null : fields[13].Trim()
                                            };

                                            tempOrderList.Add(order);
                                        }
                                        else if (fileName.StartsWith("TAX"))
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
                                                CUST_POST = string.IsNullOrWhiteSpace(fields[13]) ? null : fields[13].Trim()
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

                            // คำนวณค่าต่าง ๆ จากไฟล์ที่อัปโหลดเข้ามา
                            var maxBillTotal = tempTotalList
     .Where(t => !string.IsNullOrWhiteSpace(t.BILL_NO) && t.BILL_NO.All(char.IsDigit))
     .Select(t => int.Parse(t.BILL_NO))
     .DefaultIfEmpty(0)
     .Max();

                            var maxBillOrder = tempOrderList
                                .Where(o => !string.IsNullOrWhiteSpace(o.BILL_NO) && o.BILL_NO.All(char.IsDigit))
                                .Select(o => int.Parse(o.BILL_NO))
                                .DefaultIfEmpty(0)
                                .Max();

                            var sumQtyTotal = tempTotalList.Sum(t => t.TOTAL_QTY ?? 0);
                            var sumQtyOrder = tempOrderList.Sum(o => o.TOTAL_QTY ?? 0);


                            var totalBillTaxCount = tempTotalList.Count(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID));
                            var taxBillTaxCount = tempTaxList.Count(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID));


                            var sumTotalAmountInvat = tempTotalList.Sum(t => t.TOTAL_AMT_INCVAT ?? 0);
                            var sumOrderAmountInvat = tempOrderList.Sum(o => o.AMOUNT_INVAT ?? 0);

                            var sumQtyTotalTax = tempTotalList
    .Where(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID))
    .Sum(t => t.TOTAL_QTY ?? 0);

                            var sumQtyTax = tempTaxList
                                .Where(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID))
                                .Sum(t => t.TOTAL_QTY ?? 0);

                            var sumTotalAmountInvatTax = tempTotalList
                                .Where(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID))
                                .Sum(t => t.TOTAL_AMT_INCVAT ?? 0);

                            var sumTaxNetAmount = tempTaxList
                                .Where(t => !string.IsNullOrWhiteSpace(t.BILL_TAX_ID))
                                .Sum(t => t.TOTAL_NETAMT_INCVAT ?? 0);
                            var isTaxDataValid = (totalBillTaxCount == taxBillTaxCount) &&
                     (sumQtyTotalTax == sumQtyTax) &&
                     (sumTotalAmountInvatTax == sumTaxNetAmount);


                            foreach (var processedFile in filesToProcess)
                            {
                                processedFile.FILE_STATUS = (maxBillTotal == maxBillOrder &&
                                                             sumQtyTotal == sumQtyOrder &&
                                                             totalBillTaxCount == taxBillTaxCount &&
                                                             sumTotalAmountInvat == sumOrderAmountInvat && isTaxDataValid)
                                                          ? "P" : "E";

                                _context.ImportFiles.Update(processedFile);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Error processing file: {FileName}", file.FILE_NAME);
                            _context.ImportFiles.Update(file);
                        }
                    }

                    // บันทึกข้อมูลเข้า Database
                    _context.ImportTempTotalFile.AddRange(tempTotalList);
                    _context.ImportTempOrderFile.AddRange(tempOrderList);
                    _context.ImportTempTaxFile.AddRange(tempTaxList);
                    _context.SaveChanges();
                    transaction.Commit();
                    List<FairDataDTO> fairData = GetFairData();

                   


                    Responsemessage resp = new Responsemessage()
                    {
                        success = true,
                        message = "✅ อัปโหลดไฟล์สำเร็จ!"
                    };
                   
                    IndexResponse indexResponse = new IndexResponse()
                    {
                        responsemessage = resp
                    };

                   
                    UploadFairData uploadFairData = new UploadFairData()
                    {
                        FairData = data.FairData,
                        responsemessage = new Responsemessage() { success = true, message = "save success" }

                    };
                    uploadFairData.FairData = fairData;

                    return View(uploadFairData);
                }
                catch (Exception ex)
                {
                    string errorMesg = ex.Message;
                    transaction.Rollback();
                    _logger.LogError(ex, "Error while uploading file.");
                    return Json(new { success = false, message = "❌ เกิดข้อผิดพลาดในการอัปโหลดไฟล์! กรุณาลองใหม่" });
                }
            }
        }
        [HttpGet("GetFileStatus")]
        public JsonResult GetFileStatus()
        {
            try
            {
               
                var totalFiles = _context.ImportFiles.Count();

          
                var totalSuccess = _context.ImportFiles.Count(f => f.FILE_STATUS == "P");

                
                var totalError = _context.ImportFiles.Count(f => f.FILE_STATUS == "E");

                return new JsonResult(new
                {
                    success = true,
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


        private  List<FairDataDTO> GetFairData()
        {
            string pattern = @"\d+"; // หาเลขในชื่อไฟล์
            var fairDataList =   _context.ImportFiles
                .Include(f => f.Fair) 
                .Where(f => f.FLAG_DEL == "0") 
                .Select(f => new FairDataDTO
                {
                    FILE_ID = f.FILE_ID,
                    FAIR_ID = (int)f.FAIR_ID,
                    FILE_NAME = f.FILE_NAME,
                    FILE_STATUS = f.FILE_STATUS,
                    BOOK_ID = Regex.Match(f.FILE_NAME, pattern).Value // ดึงเฉพาะตัวเลขจากไฟล์
                })
                .ToList();

          

            return fairDataList; // ส่ง UploadFairData ไปยัง View
        }


    }

}

   
