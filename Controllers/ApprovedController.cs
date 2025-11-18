using System.Globalization;
using FairControlManagement.DTO;
using FairControlManagement.Models;
using FairControlManagement.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;

namespace FairControlManagement.Controllers
{
    public class ApprovedController : Controller
    {
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<ApprovedController> _logger;
        private readonly fairdatabaseContext _context;
        private readonly fairexpensedatabaseContext _dbcontext;
        private readonly AuthenServices _authenService;
        private readonly LogServices _logService;

        public ApprovedController(ILogger<ApprovedController> logger, fairdatabaseContext context, fairexpensedatabaseContext dbcontext,IWebHostEnvironment env, LogServices logService, AuthenServices authenService)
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
            if (string.IsNullOrEmpty(selectedRole) || (selectedRole != "1" && selectedRole != "4"))
            {
                HttpContext.Session.Remove("SelectedRole");
                HttpContext.Session.Remove("SelectedRoleName");
                return RedirectToAction("Index", "Role");
            }


            string rolesJson = HttpContext.Session.GetString("Roles");
            List<int> roleIds = rolesJson != null ? JsonConvert.DeserializeObject<List<int>>(rolesJson) : new List<int>();

            if (roleIds.Contains(1) || roleIds.Contains(4))
            {
                
                    DateTime startDate = DateTime.Now.AddMonths(-1);
                    DateTime endDate = DateTime.Now;

                var fairs = _context.FairData
                     .Where(f => f.FAIR_START_DATE <= endDate && f.FAIR_END_DATE >= startDate)
                     .Join(
                         _context.UploadsFile.Where(u => u.FLAG_DEL == "0" && u.STEP_ID == 10),
                         fair => fair.FAIR_ID,
                         upload => upload.FAIR_ID,
                         (fair, upload) => fair
                     )
                     .Distinct() 
                     .OrderByDescending(f => f.FAIR_ID)
                     .Select(f => new SelectListItem
                     {
                         Value = f.FAIR_ID.ToString(),
                         Text = $"{f.FAIR_ID} - {f.FAIR_DESC} - ({f.FAIR_START_DATE:dd/MM/yyyy} - {f.FAIR_END_DATE:dd/MM/yyyy})"
                     })
                     .ToList();



                UploadFairData response = new UploadFairData
                    {
                        selectFairItems = fairs,
                       
                    };

                        ViewBag.TotalBill = "0";
                        ViewBag.TotalQty = "0";
                        ViewBag.TotalAmount = "0.00";
                        ViewBag.TotalBillTax = "0";
                    

                    return View(response);
                }
                
   
            else
            {
                return RedirectToAction("Index", "Login");
            }
        }
     

        public IActionResult Search(DateTime? startDate = null, DateTime? endDate = null, string fairDesc = "")
        {

            var fairDataWithDates = (from uploadFile in _context.UploadsFile
                                     join fair in _context.FairData
                                         on uploadFile.FAIR_ID equals fair.FAIR_ID
                                     where uploadFile.FLAG_DEL == "0" && uploadFile.STEP_ID == 10 
                                           && fair.FAIR_START_DATE <= endDate && fair.FAIR_END_DATE >= startDate
                                     select new
                                     {
                                         fair.FAIR_ID,
                                         fair.FAIR_DESC,
                                         fair.FAIR_START_DATE,
                                         fair.FAIR_END_DATE
                                     })
                          .Distinct()
                          .ToList();

            if (startDate.HasValue && endDate.HasValue)
            {
                fairDataWithDates = fairDataWithDates
                    .Where(f => f.FAIR_START_DATE <= endDate.Value && f.FAIR_END_DATE >= startDate.Value)
                    .ToList();
            }
            else if (startDate.HasValue)
            {

                fairDataWithDates = fairDataWithDates
                    .Where(f => f.FAIR_END_DATE >= startDate.Value)
                    .ToList();
            }
            else if (endDate.HasValue)
            {
                fairDataWithDates = fairDataWithDates
            .Where(f => f.FAIR_START_DATE <= endDate.Value)
            .ToList();
            }


            if (!string.IsNullOrEmpty(fairDesc))
            {
                fairDataWithDates = fairDataWithDates
                    .Where(f => f.FAIR_DESC.Contains(fairDesc))
                    .ToList();
            }


            var fairs = fairDataWithDates
                .GroupBy(f => f.FAIR_ID)
                .Select(g => g.First())
               .OrderByDescending(f => f.FAIR_ID)
                .Select(f => new SelectListItem
                {
                    Value = f.FAIR_ID.ToString(),
                    Text = $"{f.FAIR_ID} - {f.FAIR_DESC} - ({f.FAIR_START_DATE:dd/MM/yyyy} - {f.FAIR_END_DATE:dd/MM/yyyy})"
                })
                .ToList();


            UploadFairData response = new UploadFairData
            {
                selectFairItems = fairs
            };


            ViewBag.TotalBill = "0";
            ViewBag.TotalQty = "0";
            ViewBag.TotalAmount = "0.00";
            ViewBag.TotalBillTax = "0";

            ViewBag.FairList = fairs;
            ViewBag.StartDate = startDate?.ToString("dd/MM/yyyy");
            ViewBag.EndDate = endDate?.ToString("dd/MM/yyyy");
            ViewBag.SelectedFairDesc = fairDesc;

            return View("Index", response);
        }

        public ActionResult SelectFairData(int fairId, string startDate = null, string endDate = null, string fairDesc = "")
        {
           
            try
            {
                DateTime? start = null;
                DateTime? end = null;

                if (!DateTime.TryParseExact(startDate, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime startParsed))
                    startParsed = DateTime.Now.AddMonths(-1);
                start = startParsed;

                if (!DateTime.TryParseExact(endDate, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime endParsed))
                    endParsed = DateTime.Now;
                end = endParsed;

                var fairDataQuery = from uploadFile in _context.UploadsFile
                                    join fair in _context.FairData
                                    on uploadFile.FAIR_ID equals fair.FAIR_ID
                                    where uploadFile.FLAG_DEL == "0" && uploadFile.STEP_ID == 10 
                                    select new
                                    {
                                        fair.FAIR_ID,
                                        fair.FAIR_DESC,
                                        fair.FAIR_START_DATE,
                                        fair.FAIR_END_DATE
                                    };

                if (start.HasValue && end.HasValue)
                {
                    fairDataQuery = fairDataQuery.Where(f =>
                        f.FAIR_START_DATE <= end.Value &&
                        f.FAIR_END_DATE >= start.Value);
                }
                else if (start.HasValue)
                {
                    fairDataQuery = fairDataQuery.Where(f => f.FAIR_END_DATE >= start.Value);
                }
                else if (end.HasValue)
                {
                    fairDataQuery = fairDataQuery.Where(f => f.FAIR_START_DATE <= end.Value);
                }

                if (!string.IsNullOrEmpty(fairDesc))
                {
                    fairDataQuery = fairDataQuery.Where(f => f.FAIR_DESC.Contains(fairDesc));
                }

                var fairDataWithDates = fairDataQuery
                    .AsEnumerable()
                    .GroupBy(f => f.FAIR_ID)
                    .Select(g => g.First())
                    .OrderByDescending(f => f.FAIR_ID)
                    .ToList();


                var fairs = fairDataWithDates
                    .Select(f => new SelectListItem
                    {
                        Value = f.FAIR_ID.ToString(),
                        Text = $"{f.FAIR_ID} - {f.FAIR_DESC} - ({f.FAIR_START_DATE:dd/MM/yyyy} - {f.FAIR_END_DATE:dd/MM/yyyy})"
                    })
                    .ToList();

                var groupedData = _context.UploadsFile
             .Where(f => f.FLAG_DEL == "0" && f.FAIR_ID == fairId && f.STEP_ID == 10 )
             .GroupBy(f => f.BOOK_NO)
             .Select(g => new
             {
                 TotalBill = g.FirstOrDefault().TOTAL_BILL ?? 0,
                 TotalQty = g.FirstOrDefault().TOTAL_QTY ?? 0,
                 TotalAmount = g.FirstOrDefault().TOTAL_AMOUNT ?? 0,
                 TotalBillTax = g.FirstOrDefault().TOTAL_BILLTAX ?? 0
             }).ToList();

                ViewBag.TotalBill = groupedData.Sum(g => g.TotalBill).ToString("N0");
                ViewBag.TotalQty = groupedData.Sum(g => g.TotalQty).ToString("N0");
                ViewBag.TotalAmount = groupedData.Sum(g => g.TotalAmount).ToString("N2");
                ViewBag.TotalBillTax = groupedData.Sum(g => g.TotalBillTax).ToString("N0");

                var fairInfo = _context.FairData
                    .Where(f => f.FAIR_ID == fairId)
                    .Select(f => new { f.FAIR_ID, f.FAIR_DESC, f.CUSTID })
                    .FirstOrDefault();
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
                var orderItemSummary = (
                     from uf in _context.UploadsFile
                     join o in _context.ImportOrderFile on uf.FILE_ID equals o.FILE_ID
                     join ot in _context.ImportOrderItem on o.ORD_DETAIL_ID equals ot.ORD_DETAIL_ID
                     where uf.FLAG_DEL == "0" && o.FLAG_DEL == "0"
                     group ot by uf.BOOK_NO into g
                     select new
                     {
                         BOOK_NO = g.Key,
                         SUM_NEW_NET_PRICE_EXCVAT = g.Sum(x => (decimal?)x.NEW_NET_PRICE_EXCVAT) ?? 0
                     }
                 ).ToDictionary(x => x.BOOK_NO, x => x.SUM_NEW_NET_PRICE_EXCVAT);


                var fairDataTable = _context.UploadsFile
                    .Where(f => f.FLAG_DEL == "0" && f.FAIR_ID == fairId && f.STEP_ID == 10 )
                    .ToList()
                    .GroupBy(f => f.BOOK_NO)
                    .SelectMany(group =>
                    {
                        var bookId = group.Key;
                        var fileList = new List<FairDataDTO>();

                        orderItemSummary.TryGetValue(bookId, out var sumNewNetPriceExcVat);
                        var totalFile = group.FirstOrDefault(f => f.FILE_NAME.Contains("TOTAL") || f.FILE_NAME.Contains("STOT"));
                        var taxFile = group.FirstOrDefault(f => f.FILE_NAME.Contains("TAX") || f.FILE_NAME.Contains("STAX"));

                        var reportHeaders = _context.ReportBookHeader
                         .Select(r => new
                         {
                             r.BOOK_ID,
                             r.TOTAL_QTY,
                             r.TOTAL_AMOUNT,
                             r.TAX_TOTAL_BILL,
                             r.TAX_TOTAL_QTY,
                             r.TAX_TOTAL_AMOUNT,
                             r.BILL_END,
                             r.CANCEL_BILL_COUNT,
                             r.TAX_TOTAL_VAT
                         })
                         .AsEnumerable()
                         .GroupBy(r => r.BOOK_ID)
                         .ToDictionary(g => g.Key, g => g.First());

                        var filesTotalList = _context.ImportTotalFile
                            .Where(t => t.FLAG_DEL == "0" && t.BILL_STATUS != "cancelled")
                            .ToList();

                        var bookTotalList = filesTotalList.Where(t => t.BOOK_NO == bookId).ToList();
                        reportHeaders.TryGetValue(bookId, out var reportHeader);

                        if (totalFile != null)
                        {
                            var emp = employees.FirstOrDefault(e => e.EMP_ID == totalFile.CREATED_BY);

                            string createdByName = emp != null
                                ? $"{totalFile.CREATED_BY} - {emp.EMP_NAME} {emp.EMP_SURNAME}"
                                : totalFile.CREATED_BY;

                            var dto = new FairDataDTO
                            {
                                FILE_ID = totalFile.FILE_ID,
                                FAIR_ID = totalFile.FAIR_ID ?? 0,
                                FILE_NAME = totalFile.FILE_NAME ?? "-",
                                FAIR_STATEMENT_CODE = statementcode
                                    .FirstOrDefault(c => c.FAIR_CODE.Trim().ToLower() == (totalFile.FAIR_STATEMENT_CODE ?? "").Trim().ToLower()) is var sc && sc != null
                                    ? $"{sc.FAIR_CODE} - {sc.FAIR_NAME}"
                                    : totalFile.FAIR_STATEMENT_CODE ?? "-",

                                CUSTID = customers
                                    .FirstOrDefault(c => c.CUST_ID == totalFile.CUSTID) is var cust && cust != null
                                    ? $"{totalFile.CUSTID} - {cust.CUST_NAME}"
                                    : totalFile.CUSTID ?? "-",

                                BOOK_ID = bookId,
                                CREATED_BY = createdByName,
                                CREATED_ON = totalFile.CREATED_ON,
                                BILL_DATE = totalFile.BILL_DATE,
                                TOTAL_BILL = totalFile.TOTAL_BILL ?? 0,
                                BILL_NO_EXCVAT = bookTotalList.Where(o => string.IsNullOrEmpty(o.BILL_TAX_ID)).Count(),
                                QTY_EXCVAT = bookTotalList.Where(o => string.IsNullOrEmpty(o.BILL_TAX_ID)).Sum(o => o.TOTAL_QTY ?? 0),
                                TOTAL_AMT_EXCVAT = totalFile.TOTAL_AMT_EXCVAT ?? 0,
                                TOTAL_QTY = totalFile.TOTAL_QTY ?? 0,
                                TOTAL_AMOUNT = totalFile.TOTAL_AMOUNT ?? 0,
                                TOTAL_AMOUNT_BEFORE_VAT = sumNewNetPriceExcVat,
                                BILL_TAX_ID = (totalFile.TOTAL_BILLTAX ?? 0).ToString(),
                                TOTAL_QTY_BILLTAX = totalFile.TOTAL_QTY_BILLTAX ?? 0,
                                SUM_AMT_BILLTAX = totalFile.SUM_AMT_BILLTAX ?? 0,
                                SUM_EXCAMT_BILLTAX = taxFile?.SUM_EXCAMT_BILLTAX ?? 0,
                                FAIR_DESC = fairInfo != null ? fairInfo.FAIR_DESC : "-",
                                TOTAL_BILLNO_REPORT = (reportHeader != null) ? (reportHeader.BILL_END - (reportHeader.CANCEL_BILL_COUNT ?? 0)) : 0,
                                TOTAL_QTY_REPORT = reportHeader?.TOTAL_QTY ?? 0,
                                TOTAL_AMOUNT_REPORT = reportHeader?.TOTAL_AMOUNT ?? 0,
                                TAX_TOTAL_BILL_REPORT = reportHeader?.TAX_TOTAL_BILL ?? 0,
                                TAX_TOTAL_QTY_REPORT = reportHeader?.TAX_TOTAL_QTY ?? 0,
                                TAX_TOTAL_AMOUNT_INCVAT_REPORT = reportHeader?.TAX_TOTAL_AMOUNT ?? 0,
                                TAX_TOTAL_AMOUNT_EXCVAT_REPORT = (reportHeader?.TAX_TOTAL_AMOUNT ?? 0m) - (reportHeader?.TAX_TOTAL_VAT ?? 0m)


                            };


                            dto.DIFF_BILL_TAX_ID = false;
                            dto.DIFF_TOTAL_QTY_BILLTAX = false;
                            dto.DIFF_SUM_AMT_BILLTAX = false;
                            dto.DIFF_SUM_AMT_EXCVAT_BILLTAX = false;
                            dto.DIFF_TOTAL_BILL = false;
                            dto.DIFF_TOTAL_QTY = false;
                            dto.DIFF_TOTAL_AMOUNT = false;


                            bool hasPdfData =
                                (dto.TAX_TOTAL_BILL_REPORT.HasValue && dto.TAX_TOTAL_BILL_REPORT.Value != 0) ||
                                (dto.TAX_TOTAL_QTY_REPORT.HasValue && dto.TAX_TOTAL_QTY_REPORT.Value != 0) ||
                                (dto.TAX_TOTAL_AMOUNT_INCVAT_REPORT.HasValue && dto.TAX_TOTAL_AMOUNT_INCVAT_REPORT.Value != 0) ||
                                (dto.TAX_TOTAL_AMOUNT_EXCVAT_REPORT.HasValue && dto.TAX_TOTAL_AMOUNT_EXCVAT_REPORT.Value != 0) ||
                                (dto.TOTAL_BILLNO_REPORT.HasValue && dto.TOTAL_BILLNO_REPORT.Value != 0) ||
                                (dto.TOTAL_QTY_REPORT.HasValue && dto.TOTAL_QTY_REPORT.Value != 0) ||
                                (dto.TOTAL_AMOUNT_REPORT.HasValue && dto.TOTAL_AMOUNT_REPORT.Value != 0);

                            if (hasPdfData)
                            {
                                dto.DIFF_BILL_TAX_ID = (dto.BILL_TAX_ID ?? "") != (dto.TAX_TOTAL_BILL_REPORT?.ToString() ?? "");
                                dto.DIFF_TOTAL_QTY_BILLTAX = (dto.TOTAL_QTY_BILLTAX ?? 0) != (dto.TAX_TOTAL_QTY_REPORT ?? 0);
                                dto.DIFF_SUM_AMT_BILLTAX = (dto.SUM_AMT_BILLTAX ?? 0) != (dto.TAX_TOTAL_AMOUNT_INCVAT_REPORT ?? 0);
                                dto.DIFF_SUM_AMT_EXCVAT_BILLTAX = (dto.SUM_EXCAMT_BILLTAX ?? 0) != (dto.TAX_TOTAL_AMOUNT_EXCVAT_REPORT ?? 0);
                                dto.DIFF_TOTAL_BILL = (dto.TOTAL_BILL ?? 0) != (dto.TOTAL_BILLNO_REPORT ?? 0);
                                dto.DIFF_TOTAL_QTY = (dto.TOTAL_QTY ?? 0) != (dto.TOTAL_QTY_REPORT ?? 0);
                                dto.DIFF_TOTAL_AMOUNT = (dto.TOTAL_AMOUNT ?? 0) != (dto.TOTAL_AMOUNT_REPORT ?? 0);
                            }


                            dto.IS_INCORRECT =
                                dto.DIFF_BILL_TAX_ID ||
                                dto.DIFF_TOTAL_QTY_BILLTAX ||
                                dto.DIFF_SUM_AMT_BILLTAX ||
                                dto.DIFF_SUM_AMT_EXCVAT_BILLTAX ||
                                dto.DIFF_TOTAL_BILL ||
                                dto.DIFF_TOTAL_QTY ||
                                dto.DIFF_TOTAL_AMOUNT;


                            fileList.Add(dto);

                        }

                        return fileList;
                    })
                    .OrderBy(x => x.BILL_DATE)
                    .ToList();

                

                UploadFairData response = new UploadFairData
                {
                    selectFairItems = fairs,
                    FairData = fairDataTable,
                    SelectFairId = fairId
                };

                ViewBag.StartDate = startDate;
                ViewBag.EndDate = endDate;
                ViewBag.SelectedFairDesc = fairDesc;

                return View("Index", response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching fair data");
                return View("Index", new UploadFairData
                {
                    selectFairItems = new List<SelectListItem>(),
                    FairData = new List<FairDataDTO>()
                });
            }
        }

        public IActionResult GetFileDetail(int fileId, string fileType)
        {
            try
            {
               
                var file = _context.UploadsFile.FirstOrDefault(f => f.FILE_ID == fileId && f.FLAG_DEL == "0");

                if (file == null)
                {
                    return NotFound("File not found.");
                }

                var bookId = file.BOOK_NO;

        
                var fileIdsInSameBook = _context.UploadsFile
                    .Where(f => f.BOOK_NO == bookId && f.FLAG_DEL == "0")
                    .Select(f => f.FILE_ID)
                    .ToList();

                var model = new UploadFairData
                {
                    CurrentFileType = fileType.ToUpper()
                };

                switch (fileType.ToUpper())
                {
                    case "TOTAL":
                        model.ImportTotalFile = _context.ImportTotalFile
                            .Join(_context.UploadsFile,
                                total => total.FILE_ID,
                                file => file.FILE_ID,
                                (total, file) => new { total, file })
                            .Where(x => x.file.BOOK_NO == bookId && x.file.FLAG_DEL == "0")
                            .Select(x => x.total)
                            .ToList();
                        break;

                    case "ORDER":
                        model.ImportOrderFile = _context.ImportOrderFile
                            .Join(_context.UploadsFile,
                                order => order.FILE_ID,
                                file => file.FILE_ID,
                                (order, file) => new { order, file })
                            .Where(x => x.file.BOOK_NO == bookId && x.file.FLAG_DEL == "0")
                            .Select(x => x.order)
                            .ToList();
                        break;

                    case "TAX":
                        model.ImportTaxFile = _context.ImportTaxFile
                            .Join(_context.UploadsFile,
                                tax => tax.FILE_ID,
                                file => file.FILE_ID,
                                (tax, file) => new { tax, file })
                            .Where(x => x.file.BOOK_NO == bookId && x.file.FLAG_DEL == "0")
                            .Select(x => x.tax)
                            .ToList();
                        break;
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
        public async Task<IActionResult> Save(string SaveForm, string selectedBookIds, string ApprovedNote, string incorrectBookIds)
        {
            string empId = HttpContext.Session.GetString("EMP_ID") ?? "Unknown";
            string url = HttpContext.Request.Path;
            string ip = HttpContext.Connection.RemoteIpAddress?.ToString();

            try
            {
                if (!string.IsNullOrEmpty(selectedBookIds))
                {
                    var bookIds = selectedBookIds.Split(',', StringSplitOptions.RemoveEmptyEntries);
                    var incorrectIds = (incorrectBookIds ?? "")
                        .Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .ToHashSet();

                    foreach (var bookId in bookIds)
                    {
                        var filesToUpdate = _context.UploadsFile
                            .Where(f => f.BOOK_NO == bookId)
                            .ToList();

                        foreach (var file in filesToUpdate)
                        {
                            file.STEP_ID = 20;
                            file.APPROVED_BY = empId;
                            file.APPROVED_ON = DateTime.Now;


                            if (incorrectIds.Contains(file.BOOK_NO) && !string.IsNullOrEmpty(ApprovedNote))
                            {
                                file.APPROVED_RESULT = ApprovedNote.Trim();
                            }
                        }
                    }

                    _context.SaveChanges();
                    await _logService.SaveLog("APPROVED", $"APPROVED BOOKNO: {selectedBookIds}", "อนุมัติข้อมูลสำเร็จ", empId, url, ip);
                    TempData["SaveSuccess"] = "Approved Success!";
                }
                else
                {
                    TempData["ErrorMessage"] = "กรุณาเลือกไฟล์ก่อน!";
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("เกิดข้อผิดพลาด: " + ex.Message);
                TempData["ErrorMessage"] = "เกิดข้อผิดพลาดระหว่างบันทึกข้อมูล!";
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> RejectData(string selectedBookIds,string rejectNote)
        {
            string empId = HttpContext.Session.GetString("EMP_ID") ?? "Unknown";
            string url = HttpContext.Request.Path;
            string ip = HttpContext.Connection.RemoteIpAddress?.ToString();

            try
            {
                if (!string.IsNullOrEmpty(selectedBookIds))
                {
                    var bookIds = selectedBookIds.Split(',');

                    foreach (var bookId in bookIds)
                    {
                 
                        var filesToUpdate = _context.UploadsFile
                            .Where(f => f.BOOK_NO == bookId && f.FLAG_DEL == "0")
                            .ToList();

                        foreach (var file in filesToUpdate)
                        {
                      
                            file.STEP_ID = 30;
                            file.FLAG_DEL = "1";
                            file.REJECTED_BY = empId;
                            file.REJECTED_ON = DateTime.Now;
                            file.REJECTED_RESULT = rejectNote;



                            var totalFiles = _context.ImportTotalFile
                                .Where(t => t.FILE_ID == file.FILE_ID)
                                .ToList();
                            totalFiles.ForEach(t => t.FLAG_DEL = "1");

                    
                            var orderFiles = _context.ImportOrderFile
                                .Where(o => o.FILE_ID == file.FILE_ID)
                                .ToList();
                            orderFiles.ForEach(o => o.FLAG_DEL = "1");

                            var orderItemIdsInt = orderFiles
                             .Select(o => o.ORD_DETAIL_ID)
                             .ToList();

                            foreach (var ordId in orderItemIdsInt)
                            {
                                var orderItems = _context.ImportOrderItem
                                    .Where(i => i.ORD_DETAIL_ID == ordId)
                                    .ToList(); 

                                orderItems.ForEach(i => i.FLAG_DEL = "1");
                            }



                            var taxFiles = _context.ImportTaxFile
                                .Where(t => t.FILE_ID == file.FILE_ID)
                                .ToList();
                            taxFiles.ForEach(t => t.FLAG_DEL = "1");
                        }
                    }

             
                    await _context.SaveChangesAsync();

                    await _logService.SaveLog("REJECTED", $"REJECTED BOOKNO: {selectedBookIds}", "ปฏิเสธข้อมูลสำเร็จ", empId, url, ip);
                    TempData["SaveSuccess"] = "Rejected Success!";
                }
                else
                {
                    TempData["ErrorMessage"] = "กรุณาเลือกไฟล์ก่อน!";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error rejecting data");
                TempData["ErrorMessage"] = "เกิดข้อผิดพลาดระหว่างบันทึกข้อมูล!";
            }

            return RedirectToAction("Index");
        }


    }
}
