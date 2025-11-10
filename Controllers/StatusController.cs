using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using FairControlManagement.DTO;
using FairControlManagement.Models;
using FairControlManagement.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;

namespace FairControlManagement.Controllers
{
    public class StatusController : Controller
    {
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<StatusController> _logger;
        private readonly fairdatabaseContext _context;
        private readonly fairexpensedatabaseContext _dbcontext;
        private readonly AuthenServices _authenService;
        private readonly LogServices _logService;

        public StatusController(ILogger<StatusController> logger, fairdatabaseContext context,fairexpensedatabaseContext dbcontext, IWebHostEnvironment env, LogServices logService, AuthenServices authenService)
        {
            _env = env;
            _logger = logger;
            _context = context;
            _dbcontext = dbcontext;
            _authenService = authenService;
            _logService = logService;
        }

        public IActionResult Index()
        {
            var userProfile = HttpContext.Session.GetString("UserProfile");
            if (string.IsNullOrEmpty(userProfile))
                return RedirectToAction("Index", "Login");

            string selectedRole = HttpContext.Session.GetString("SelectedRole");
            if (string.IsNullOrEmpty(selectedRole))
            {
                HttpContext.Session.Remove("SelectedRole");
                HttpContext.Session.Remove("SelectedRoleName");
                return RedirectToAction("Index", "Role");
            }

            string rolesJson = HttpContext.Session.GetString("Roles");
            List<int> roleIds = rolesJson != null
                ? JsonConvert.DeserializeObject<List<int>>(rolesJson)
                : new List<int>();

            if (!(roleIds.Contains(1) || roleIds.Contains(9) || roleIds.Contains(4)))
                return RedirectToAction("Index", "Login");

            var startDate = DateTime.Now.AddMonths(-1);
            var endDate = DateTime.Now;

        
            var fairs = _context.FairData
                .Where(f => f.FAIR_START_DATE >= startDate &&
                            f.FAIR_END_DATE <= endDate &&
                            _context.UploadsFile.Any(u => u.FLAG_DEL == "0" && u.FAIR_ID == f.FAIR_ID))
                .OrderByDescending(f => f.FAIR_END_DATE)
                .Select(f => new SelectListItem
                {
                    Value = f.FAIR_ID.ToString(),
                    Text = $"{f.FAIR_ID} - {f.FAIR_DESC} - ({f.FAIR_START_DATE:dd/MM/yyyy} - {f.FAIR_END_DATE:dd/MM/yyyy})"
                })
                .ToList();

       
            var uploadBooksQuery = (
                from u in _context.UploadsFile
                join f in _context.FairData on u.FAIR_ID equals f.FAIR_ID
                where u.FLAG_DEL == "0"
                      && u.FILE_STATUS != "E"
                      && u.FILE_STATUS != "U"
                      && f.FAIR_START_DATE >= startDate
                      && f.FAIR_END_DATE <= endDate
                select new { u.BOOK_NO, u.STEP_ID }
            ).ToList();

      
            var uploadBooks = uploadBooksQuery
                .Select(x => new
                {
                    BookNo = (x.BOOK_NO ?? "").Trim().ToLower(),
                    StepId = x.STEP_ID ?? 0
                })
                .ToList();

            ViewBag.TotalBook = uploadBooks.Select(b => b.BookNo).Distinct().Count();
            ViewBag.TotalBookImport = uploadBooks.Where(b => b.StepId == 10).Select(b => b.BookNo).Distinct().Count();
            ViewBag.TotalBookApproved = uploadBooks.Where(b => b.StepId == 20).Select(b => b.BookNo).Distinct().Count();

            var customersDict = _dbcontext.MasCust
                .Where(c => c.FLAG_STATUS == "A")
                .Select(c => new { c.CUST_ID, c.CUST_NAME })
                .ToDictionary(c => c.CUST_ID, c => c.CUST_NAME);

            var statementDict = _dbcontext.MasFair
                .Where(c => c.FLAG_STATUS == "A")
                .Select(c => new { c.FAIR_CODE, c.FAIR_NAME })
                .ToDictionary(c => c.FAIR_CODE.Trim().ToLower(), c => c.FAIR_NAME);

            var orderItemSummary = (
                from o in _context.ImportOrderFile
                join ot in _context.ImportOrderItem on o.ORD_DETAIL_ID equals ot.ORD_DETAIL_ID
                group ot by o.FILE_ID into g
                select new
                {
                    FILE_ID = g.Key,
                    SUM_QTY = g.Sum(x => (int?)x.QTY) ?? 0,
                    SUM_NEW_VAT_AMT = g.Sum(x => (decimal?)x.NEW_VAT_AMT) ?? 0,
                    SUM_NEW_NET_PRICE_EXCVAT = g.Sum(x => (decimal?)x.NEW_NET_PRICE_EXCVAT) ?? 0,
                    SUM_NEW_NET_PRICE_INCVAT = g.Sum(x => (decimal?)x.NET_PRICE_INCVAT) ?? 0
                }
            ).ToList()
             .ToDictionary(x => x.FILE_ID, x => x);

            var uploads = (
                from f in _context.UploadsFile
                join fair in _context.FairData on f.FAIR_ID equals fair.FAIR_ID
                join emp in _context.UsersName on f.CREATED_BY equals emp.EMP_ID into empGroup
                from emp in empGroup.DefaultIfEmpty()
                where f.FLAG_DEL == "0"
                      && f.FILE_STATUS != "E"
                      && f.FAIR_ID.HasValue
                      && fair.FAIR_START_DATE >= startDate
                      && fair.FAIR_END_DATE <= endDate
                select new
                {
                    File = f,
                    Fair = fair,
                    Emp = emp
                }
            ).AsNoTracking().ToList();

           
            var fairDataTable = uploads.Select(x =>
            {
                var f = x.File;
                var fair = x.Fair;
                var emp = x.Emp;

                orderItemSummary.TryGetValue(f.FILE_ID, out var summary);

                string fairCode = (f.FAIR_STATEMENT_CODE ?? "").Trim().ToLower();
                string fairName = statementDict.ContainsKey(fairCode)
                    ? $"{fairCode} - {statementDict[fairCode]}"
                    : f.FAIR_STATEMENT_CODE ?? "-";

                string custName = customersDict.ContainsKey(f.CUSTID)
                    ? $"{f.CUSTID} - {customersDict[f.CUSTID]}"
                    : f.CUSTID ?? "-";

                string empName = emp != null
                    ? $"{emp.EMP_NAME} {emp.EMP_SURNAME}"
                    : string.Empty;

                return new FairDataDTO
                {
                    FILE_ID = f.FILE_ID,
                    FAIR_ID = f.FAIR_ID ?? 0,
                    FILE_NAME = f.FILE_NAME ?? "-",
                    FAIR_STATEMENT_CODE = fairName,
                    CUST_NAME = custName,
                    APPROVED_BY = f.APPROVED_BY ?? "-",
                    APPROVED_ON = f.APPROVED_ON,
                    BOOK_ID = f.BOOK_NO ?? "-",
                    CREATED_BY = $"{f.CREATED_BY} - {empName}",
                    CREATED_ON = f.CREATED_ON,
                    BILL_DATE = f.BILL_DATE,
                    STEP_ID = f.STEP_ID,
                    FAIR_DESC = fair.FAIR_DESC ?? "-",
                    SUM_QTY = summary?.SUM_QTY ?? 0,
                    SUM_NEW_VAT_AMT = summary?.SUM_NEW_VAT_AMT ?? 0,
                    SUM_NEW_NET_PRICE_EXCVAT = summary?.SUM_NEW_NET_PRICE_EXCVAT ?? 0,
                    SUM_NETPRICE_INCVAT = summary?.SUM_NEW_NET_PRICE_INCVAT ?? 0
                };
            })
            .OrderBy(x => x.BILL_DATE == null)
            .ThenBy(x => x.BILL_DATE)
            .ToList();

         
            UploadFairData response = new UploadFairData
            {
                selectFairItems = fairs,
                FairData = fairDataTable,
            };

            return View(response);
        }


        public IActionResult SearchFairDate(DateTime? startDate = null, DateTime? endDate = null, string fairDesc = "")
        {
            var fairDataWithDates = (
                from uploadFile in _context.UploadsFile
                join fair in _context.FairData on uploadFile.FAIR_ID equals fair.FAIR_ID
                where uploadFile.FLAG_DEL == "0"
                select new
                {
                    fair.FAIR_ID,
                    fair.FAIR_DESC,
                    fair.FAIR_START_DATE,
                    fair.FAIR_END_DATE
                })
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
                .OrderByDescending(f => f.FAIR_END_DATE)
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

            ViewBag.TotalBook = "0";
            ViewBag.TotalBookImport = "0";
            ViewBag.TotalBookApproved = "0";

            ViewBag.FairList = fairs;
            ViewBag.StartDate = startDate?.ToString("dd/MM/yyyy");
            ViewBag.EndDate = endDate?.ToString("dd/MM/yyyy");
            ViewBag.SelectedFairDesc = fairDesc;

            return View("Index", response);
        }

        public IActionResult SearchBillDate(DateTime? billStart = null, DateTime? billEnd = null, string fairDesc = "")
        {
            var fairDataWithDates = _context.FairData
                .Where(f => _context.UploadsFile.Any(u => u.FAIR_ID == f.FAIR_ID && u.FLAG_DEL == "0"))
                .Select(f => new
                {
                    f.FAIR_ID,
                    f.FAIR_DESC,
                    BillStart = _context.UploadsFile
                        .Where(u => u.FAIR_ID == f.FAIR_ID && u.FLAG_DEL == "0")
                        .Min(u => (DateTime?)u.BILL_DATE),
                    BillEnd = _context.UploadsFile
                        .Where(u => u.FAIR_ID == f.FAIR_ID && u.FLAG_DEL == "0")
                        .Max(u => (DateTime?)u.BILL_DATE)
                })
                .ToList();


            if (billStart.HasValue && billEnd.HasValue)
            {
                fairDataWithDates = fairDataWithDates
                    .Where(f => _context.UploadsFile.Any(u =>
                        u.FAIR_ID == f.FAIR_ID &&
                        u.FLAG_DEL == "0" &&
                        u.BILL_DATE >= billStart.Value &&
                        u.BILL_DATE <= billEnd.Value))
                    .ToList();
            }
            else if (billStart.HasValue)
            {
                fairDataWithDates = fairDataWithDates
                    .Where(f => _context.UploadsFile.Any(u =>
                        u.FAIR_ID == f.FAIR_ID &&
                        u.FLAG_DEL == "0" &&
                        u.BILL_DATE >= billStart.Value))
                    .ToList();
            }
            else if (billEnd.HasValue)
            {
                fairDataWithDates = fairDataWithDates
                    .Where(f => _context.UploadsFile.Any(u =>
                        u.FAIR_ID == f.FAIR_ID &&
                        u.FLAG_DEL == "0" &&
                        u.BILL_DATE <= billEnd.Value))
                    .ToList();
            }

            if (!string.IsNullOrEmpty(fairDesc))
                fairDataWithDates = fairDataWithDates
                    .Where(f => f.FAIR_DESC.Contains(fairDesc))
                    .ToList();

            var fairs = fairDataWithDates
                .OrderByDescending(f => f.BillEnd)
                .Select(f => new SelectListItem
                {
                    Value = f.FAIR_ID.ToString(),
                    Text = $"{f.FAIR_ID} - {f.FAIR_DESC} - ({f.BillStart:dd/MM/yyyy} - {f.BillEnd:dd/MM/yyyy})"
                })
                .ToList();

            UploadFairData response = new UploadFairData
            {
                selectFairItems = fairs
            };

            ViewBag.billStart = billStart?.ToString("dd/MM/yyyy");
            ViewBag.billEnd = billEnd?.ToString("dd/MM/yyyy");
            ViewBag.SelectedFairDesc = fairDesc;

            ViewBag.TotalBook = "0";
            ViewBag.TotalBookImport = "0";
            ViewBag.TotalBookApproved = "0";
            ViewBag.FairList = fairs;

            return View("Index", response);
        }



        public ActionResult SelectFairData(int? fairId, string startDate = null, string endDate = null, string billStart = null, string billEnd = null, string fairDesc = "")
        {
            try
            {
                int selectedFairId = fairId ?? 0;

                DateTime? fairStart = ParseDate(startDate);
                DateTime? fairEnd = ParseDate(endDate);
                DateTime? billStartDate = ParseDate(billStart);
                DateTime? billEndDate = ParseDate(billEnd);

                bool searchByBillDate = billStartDate.HasValue && billEndDate.HasValue;

                var uploadQuery = _context.UploadsFile
                    .Where(u => u.FLAG_DEL == "0" && u.FILE_STATUS != "E");

                var fairQuery = _context.FairData.AsQueryable();

                var billDateRange = _context.UploadsFile
                    .Where(u => u.FLAG_DEL == "0")
                    .GroupBy(u => u.FAIR_ID)
                    .Select(g => new
                    {
                        FAIR_ID = g.Key,
                        BILL_MIN = g.Min(x => x.BILL_DATE),
                        BILL_MAX = g.Max(x => x.BILL_DATE)
                    });

                var fairQueryForDropdown = _context.FairData
            .Where(f => _context.UploadsFile.Any(u => u.FLAG_DEL == "0" && u.FAIR_ID == f.FAIR_ID));

                if (billStartDate.HasValue || billEndDate.HasValue)
                {

                    fairQueryForDropdown = fairQueryForDropdown.Where(f =>
                        _context.UploadsFile.Any(u =>
                            u.FAIR_ID == f.FAIR_ID &&
                            u.FLAG_DEL == "0" &&
                            (!billStartDate.HasValue || u.BILL_DATE >= billStartDate) &&
                            (!billEndDate.HasValue || u.BILL_DATE <= billEndDate)
                        )
                    );
                }
                else if (fairStart.HasValue || fairEnd.HasValue)
                {

                    fairQueryForDropdown = fairQueryForDropdown.Where(f =>
                        (!fairStart.HasValue || f.FAIR_END_DATE >= fairStart) &&
                        (!fairEnd.HasValue || f.FAIR_START_DATE <= fairEnd)
                    );
                }
                if (searchByBillDate)
                {
                    uploadQuery = uploadQuery
                        .Where(u => u.BILL_DATE >= billStartDate && u.BILL_DATE <= billEndDate);

                    fairQuery = fairQuery.Where(f => uploadQuery.Any(u => u.FAIR_ID == f.FAIR_ID));
                }

                else if (fairStart.HasValue || fairEnd.HasValue)
                {
                    fairQuery = fairQuery.Where(f =>
                        (!fairStart.HasValue || f.FAIR_END_DATE >= fairStart) &&
                        (!fairEnd.HasValue || f.FAIR_START_DATE <= fairEnd));

                    uploadQuery =
                        from u in uploadQuery
                        join f in fairQuery on u.FAIR_ID equals f.FAIR_ID
                        select u;
                }

                if (!string.IsNullOrEmpty(fairDesc))
                {
                    fairQuery = fairQuery.Where(f => f.FAIR_DESC.Contains(fairDesc));

                    uploadQuery =
                        from u in uploadQuery
                        join f in fairQuery on u.FAIR_ID equals f.FAIR_ID
                        select u;
                }


                if (selectedFairId > 0)
                {
                    uploadQuery = uploadQuery.Where(u => u.FAIR_ID == selectedFairId);
                }

                var orderItemSummary = (
                 from o in _context.ImportOrderFile
                 join ot in _context.ImportOrderItem on o.ORD_DETAIL_ID equals ot.ORD_DETAIL_ID
                 group ot by o.FILE_ID into g
                 select new
                 {
                     FILE_ID = g.Key,
                     SUM_QTY = g.Sum(x => (int?)x.QTY) ?? 0,
                     SUM_NETPRICE_INCVAT = g.Sum(x => (decimal?)x.NET_PRICE_INCVAT) ?? 0,
                     SUM_NEW_VAT_AMT = g.Sum(x => (decimal?)x.NEW_VAT_AMT) ?? 0,
                     SUM_NEW_NET_PRICE_EXCVAT = g.Sum(x => (decimal?)x.NEW_NET_PRICE_EXCVAT) ?? 0
                 }
              ).ToDictionary(x => x.FILE_ID, x => x);

                var uploads = (
                    from u in uploadQuery
                    join f in _context.FairData on u.FAIR_ID equals f.FAIR_ID into fairGroup
                    from f in fairGroup.DefaultIfEmpty()
                    join o in _context.ImportOrderFile on u.FILE_ID equals o.FILE_ID into orderGroup
                    from o in orderGroup.DefaultIfEmpty()
                    join ot in _context.ImportOrderItem on o.ORD_DETAIL_ID equals ot.ORD_DETAIL_ID into orderitemGroup
                    from ot in orderitemGroup.DefaultIfEmpty()
                    join emp in _context.UsersName on u.CREATED_BY equals emp.EMP_ID into empGroup
                    from emp in empGroup.DefaultIfEmpty()
                    select new { u, f, emp,ot }
                ).ToList();


                var customers = _dbcontext.MasCust
                    .Where(c => c.FLAG_STATUS == "A")
                    .Select(c => new { c.CUST_ID, c.CUST_NAME })
                    .ToList();

                var statementcode = _dbcontext.MasFair
                    .Where(c => c.FLAG_STATUS == "A")
                    .Select(c => new { c.FAIR_CODE, c.FAIR_NAME })
                    .ToList();


                var fairDataTable = uploads
                  .Select(x =>
                  {
                      orderItemSummary.TryGetValue(x.u.FILE_ID, out var sum);

                      return new FairDataDTO
                      {
                          FILE_ID = x.u.FILE_ID,
                          FAIR_ID = x.u.FAIR_ID ?? 0,
                          FILE_NAME = x.u.FILE_NAME ?? "-",
                          FAIR_STATEMENT_CODE =
                              statementcode.FirstOrDefault(c =>
                                  c.FAIR_CODE.Trim().ToLower() == (x.u.FAIR_STATEMENT_CODE ?? "").Trim().ToLower()) is var sc && sc != null
                                  ? $"{sc.FAIR_CODE} - {sc.FAIR_NAME}"
                                  : x.u.FAIR_STATEMENT_CODE ?? "-",
                          CUST_NAME =
                              customers.FirstOrDefault(c => c.CUST_ID == x.u.CUSTID) is var cust && cust != null
                                  ? $"{x.u.CUSTID} - {cust.CUST_NAME}"
                                  : x.u.CUSTID ?? "-",
                          APPROVED_BY = x.emp != null
                              ? $"{x.u.APPROVED_BY} - {x.emp.EMP_NAME} {x.emp.EMP_SURNAME}"
                              : x.u.APPROVED_BY,
                          APPROVED_ON = x.u.APPROVED_ON,
                          BOOK_ID = x.u.BOOK_NO ?? "-",
                          CREATED_BY = x.emp != null
                              ? $"{x.u.CREATED_BY} - {x.emp.EMP_NAME} {x.emp.EMP_SURNAME}"
                              : x.u.CREATED_BY,
                          CREATED_ON = x.u.CREATED_ON,
                          BILL_DATE = x.u.BILL_DATE,
                          STEP_ID = x.u.STEP_ID,
                          FAIR_DESC = x.f != null ? x.f.FAIR_DESC ?? "-" : "-",
                          SUM_QTY = sum?.SUM_QTY ?? 0,
                          SUM_NETPRICE_INCVAT = sum?.SUM_NETPRICE_INCVAT ?? 0,
                          SUM_NEW_VAT_AMT = sum?.SUM_NEW_VAT_AMT ?? 0,
                          SUM_NEW_NET_PRICE_EXCVAT = sum?.SUM_NEW_NET_PRICE_EXCVAT ?? 0
                      };
                  })
                 .OrderBy(x => x.BILL_DATE == null)
                 .ThenBy(x => x.BILL_DATE)
                  .ToList();



                var uploadBooks = uploads
                 .Select(u => new
                 {
                     BookNo = (u.u.BOOK_NO ?? "").Trim().ToLower(),
                     StepId = u.u.STEP_ID ?? 0
                 })
                 .ToList();


                ViewBag.TotalBook = uploadBooks.Select(b => b.BookNo).Distinct().Count();
                ViewBag.TotalBookImport = uploadBooks.Where(b => b.StepId == 10).Select(b => b.BookNo).Distinct().Count();
                ViewBag.TotalBookApproved = uploadBooks.Where(b => b.StepId == 20).Select(b => b.BookNo).Distinct().Count();

                var fairs = (from f in fairQueryForDropdown
                             join b in billDateRange on f.FAIR_ID equals b.FAIR_ID into fb
                             from b in fb.DefaultIfEmpty()
                             orderby f.FAIR_END_DATE descending
                             select new SelectListItem
                             {
                                 Value = f.FAIR_ID.ToString(),
                                 Text = $"{f.FAIR_ID} - {f.FAIR_DESC} - (" +
                        (

                            (billStartDate.HasValue || billEndDate.HasValue)
                                ? (b != null && b.BILL_MIN != null && b.BILL_MAX != null
                                    ? $"{b.BILL_MIN:dd/MM/yyyy} - {b.BILL_MAX:dd/MM/yyyy}"
                                    : "-")

                                : $"{f.FAIR_START_DATE:dd/MM/yyyy} - {f.FAIR_END_DATE:dd/MM/yyyy}"
                        ) +
                        ")"
                             })
             .ToList();



                UploadFairData response = new UploadFairData
                {
                    selectFairItems = fairs,
                    SelectFairId = fairId,
                    FairData = fairDataTable
                };

                ViewBag.StartDate = startDate;
                ViewBag.EndDate = endDate;
                ViewBag.billStart = billStart;
                ViewBag.billEnd = billEnd;
                ViewBag.SelectedFairDesc = fairDesc;
                ViewBag.SelectedFairId = selectedFairId;
                ViewBag.FairList = fairs;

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

        private DateTime? ParseDate(string date)
        {
            if (string.IsNullOrEmpty(date)) return null;
            if (DateTime.TryParseExact(date, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsed))
                return parsed;
            return null;
        }

        public IActionResult GetFileDetail(int fileId, string fileType)
        {
            try
            {
                if (string.IsNullOrEmpty(fileType))
                {
                    return BadRequest("File type is required.");
                }

                var file = _context.UploadsFile.FirstOrDefault(f => f.FILE_ID == fileId);
              

                if (file == null )
                {
                    return NotFound("File not found.");
                }

                var bookId = file?.BOOK_NO ;

                if (bookId == null)
                {
                    return NotFound("Book number not found.");
                }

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
                            .Where(x => x.file.BOOK_NO == bookId)
                            .Select(x => x.total)
                            .ToList();

                       
                        break;

                    case "ORDER":
                        model.ImportOrderFile = _context.ImportOrderFile
                            .Join(_context.UploadsFile,
                                order => order.FILE_ID,
                                file => file.FILE_ID,
                                (order, file) => new { order, file })
                            .Where(x => x.file.BOOK_NO == bookId)
                            .Select(x => x.order)
                            .ToList();

                     
                        break;

                    case "TAX":
                        model.ImportTaxFile = _context.ImportTaxFile
                            .Join(_context.UploadsFile,
                                tax => tax.FILE_ID,
                                file => file.FILE_ID,
                                (tax, file) => new { tax, file })
                            .Where(x => x.file.BOOK_NO == bookId)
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

    }

}