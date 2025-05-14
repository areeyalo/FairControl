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
            {
                return RedirectToAction("Index", "Login");
            }

            string selectedRole = HttpContext.Session.GetString("SelectedRole");
            if (string.IsNullOrEmpty(selectedRole))
            {
                HttpContext.Session.Remove("SelectedRole");
                HttpContext.Session.Remove("SelectedRoleName");
                return RedirectToAction("Index", "Role");
            }

            string rolesJson = HttpContext.Session.GetString("Roles");
            List<int> roleIds = rolesJson != null ? JsonConvert.DeserializeObject<List<int>>(rolesJson) : new List<int>();

            if (roleIds.Contains(1) || roleIds.Contains(2) || roleIds.Contains(4))
            {
                var startDate = DateTime.Now.AddMonths(-1);
                var endDate = DateTime.Now;

                var fairs = _context.FairData
                    .Where(f =>
                        f.FAIR_START_DATE >= startDate &&
                        f.FAIR_END_DATE <= endDate &&
                        (
                            _context.UploadsFile.Any(u => u.FLAG_DEL == "0" && u.FAIR_ID == f.FAIR_ID) ||
                            _context.ImportFiles.Any(i => i.FLAG_DEL == "0" && i.FAIR_ID == f.FAIR_ID)
                        )
                    )
                    .OrderByDescending(f => f.FAIR_END_DATE)
                    .Select(f => new SelectListItem
                    {
                        Value = f.FAIR_ID.ToString(),
                        Text = $"{f.FAIR_ID} - {f.FAIR_DESC} - ({f.FAIR_START_DATE:dd/MM/yyyy} - {f.FAIR_END_DATE:dd/MM/yyyy})"
                    })
                    .ToList();
                  var importBooks = _context.ImportFiles
                 .Join(_context.FairData,
                     i => i.FAIR_ID,
                     f => f.FAIR_ID,
                     (i, f) => new { File = i, Fair = f })
                 .Where(x => x.File.FLAG_DEL == "0" &&
                             x.File.FILE_STATUS != "E" && 
                             x.Fair.FAIR_START_DATE >= startDate &&
                             x.Fair.FAIR_END_DATE <= endDate)
                 .Select(x => new
                 {
                     BookNo = (x.File.BOOK_NO ?? "").Trim().ToLower(),
                     StepId = x.File.STEP_ID ?? 0  
                 });

                var uploadBooks = _context.UploadsFile
                    .Join(_context.FairData,
                        u => u.FAIR_ID,
                        f => f.FAIR_ID,
                        (u, f) => new { File = u, Fair = f })
                    .Where(x => x.File.FLAG_DEL == "0" &&
                                x.File.FILE_STATUS != "E" &&
                                x.Fair.FAIR_START_DATE >= startDate &&
                                x.Fair.FAIR_END_DATE <= endDate)
                    .Select(x => new
                    {
                        BookNo = (x.File.BOOK_NO ?? "").Trim().ToLower(),
                        StepId = x.File.STEP_ID ?? 0   
                    });

                var allBooks = importBooks
                    .Concat(uploadBooks)              
                    .Where(b => !string.IsNullOrEmpty(b.BookNo))
                    .Distinct()
                    .ToList();

                ViewBag.TotalBook = allBooks
                    .Select(b => b.BookNo)
                    .Distinct()
                    .Count();

                ViewBag.TotalBookImport = allBooks
                    .Where(b => b.StepId == 10)
                    .Select(b => b.BookNo)
                    .Distinct()
                    .Count();

                ViewBag.TotalBookApproved = allBooks
                    .Where(b => b.StepId == 20)
                    .Select(b => b.BookNo)
                    .Distinct()
                    .Count();

             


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
                        f,
                        fair,
                        emp
                    }
                ).ToList(); 

               
                var imports = (
                    from f in _context.ImportFiles
                    join fair in _context.FairData on f.FAIR_ID equals fair.FAIR_ID
                    join emp in _context.UsersName on f.CREATED_BY equals emp.EMP_ID into empGroup
                    from emp in empGroup.DefaultIfEmpty()
                    where f.FLAG_DEL == "0"
                        && f.FAIR_ID.HasValue
                         && f.FILE_STATUS != "E"
                        && fair.FAIR_START_DATE >= startDate
                        && fair.FAIR_END_DATE <= endDate
                    select new
                    {
                        f,
                        fair,
                        emp
                    }
                ).ToList(); 
               
                var fairDataTable = uploads
                    .Select(x => new FairDataDTO
                    {
                        FILE_ID = x.f.FILE_ID,
                        FAIR_ID = x.f.FAIR_ID ?? 0,
                        FILE_NAME = x.f.FILE_NAME ?? "-",
                        FAIR_STATEMENT_CODE = statementcode
    .FirstOrDefault(c => c.FAIR_CODE.Trim().ToLower() == (x.f.FAIR_STATEMENT_CODE ?? "").Trim().ToLower()) is var sc && sc != null
    ? $"{sc.FAIR_CODE} - {sc.FAIR_NAME}"
    : x.f.FAIR_STATEMENT_CODE ?? "-",

                        CUST_NAME = customers.FirstOrDefault(c => c.CUST_ID == x.f.CUSTID) is var cust && cust != null
    ? $"{x.f.CUSTID} - {cust.CUST_NAME}"
    : x.f.CUSTID ?? "-",
                        APPROVED_BY = x.emp != null ? $"{x.f.APPROVED_BY} - {x.emp.EMP_NAME} {x.emp.EMP_SURNAME}" : x.f.APPROVED_BY,
                        APPROVED_ON = x.f.APPROVED_ON,
                        BOOK_ID = x.f.BOOK_NO ?? "-",
                        CREATED_BY = x.emp != null ? $"{x.f.CREATED_BY} - {x.emp.EMP_NAME} {x.emp.EMP_SURNAME}" : x.f.CREATED_BY,
                        CREATED_ON = x.f.CREATED_ON,
                        BILL_DATE = x.f.BILL_DATE,
                        STEP_ID = x.f.STEP_ID,
                        FAIR_DESC = x.fair.FAIR_DESC ?? "-"
                    })
                    .Union(imports.Select(x => new FairDataDTO
                    {
                        FILE_ID = x.f.FILE_ID,
                        FAIR_ID = x.f.FAIR_ID ?? 0,
                        FILE_NAME = x.f.FILE_NAME ?? "-",
                        FAIR_STATEMENT_CODE = statementcode
    .FirstOrDefault(c => c.FAIR_CODE.Trim().ToLower() == (x.f.FAIR_STATEMENT_CODE ?? "").Trim().ToLower()) is var sc && sc != null
    ? $"{sc.FAIR_CODE} - {sc.FAIR_NAME}"
    : x.f.FAIR_STATEMENT_CODE ?? "-",
                        CUST_NAME = customers.FirstOrDefault(c => c.CUST_ID == x.f.CUSTID) is var cust && cust != null
    ? $"{x.f.CUSTID} - {cust.CUST_NAME}"
    : x.f.CUSTID ?? "-",
                        
                        BOOK_ID = x.f.BOOK_NO ?? "-",
                        CREATED_BY = x.emp != null ? $"{x.f.CREATED_BY} - {x.emp.EMP_NAME} {x.emp.EMP_SURNAME}" : x.f.CREATED_BY,
                        CREATED_ON = x.f.CREATED_ON,
                        BILL_DATE = x.f.BILL_DATE,
                        STEP_ID = x.f.STEP_ID ?? 0,
                        FAIR_DESC = x.fair.FAIR_DESC ?? "-"
                    }))
                    .ToList();





                UploadFairData response = new UploadFairData
                {
                    selectFairItems = fairs,
                    FairData = fairDataTable,
                };


                return View(response);
            }
            else
            {
                return RedirectToAction("Index", "Login");
            }
        }


        public IActionResult Search(DateTime? startDate = null, DateTime? endDate = null, string fairDesc = "")
        {


            var fairDataWithDates = (
                 from uploadFile in _context.UploadsFile
                 join fair in _context.FairData
                 on uploadFile.FAIR_ID equals fair.FAIR_ID
                 where uploadFile.FLAG_DEL == "0" 
                 select new
                 {
                     fair.FAIR_ID,
                     fair.FAIR_DESC,
                     fair.FAIR_START_DATE,
                     fair.FAIR_END_DATE
                 })
                 .Union(
                 from importFile in _context.ImportFiles
                 join fair in _context.FairData
                 on importFile.FAIR_ID equals fair.FAIR_ID
                 where importFile.FLAG_DEL == "0"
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
                    .Where(f => f.FAIR_START_DATE >= startDate.Value && f.FAIR_END_DATE <= endDate.Value)
                    .ToList();
            }
            else if (startDate.HasValue)
            {
                fairDataWithDates = fairDataWithDates.Where(f => f.FAIR_START_DATE >= startDate.Value).ToList();
            }
            else if (endDate.HasValue)
            {
                fairDataWithDates = fairDataWithDates.Where(f => f.FAIR_END_DATE <= endDate.Value).ToList();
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
            ViewBag.TotalBookSAP = "0";

            ViewBag.FairList = fairs;
            ViewBag.StartDate = startDate?.ToString("dd/MM/yyyy");
            ViewBag.EndDate = endDate?.ToString("dd/MM/yyyy");
            ViewBag.SelectedFairDesc = fairDesc;

            return View("Index", response);
        }
        public ActionResult SelectFairData(int? fairId, string startDate = null, string endDate = null, string fairDesc = "")
        {

            try
            {
                DateTime? start = null;
                DateTime? end = null;
                int selectedFairId = fairId ?? 0;

                if (!DateTime.TryParseExact(startDate, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime startParsed))
                {
                    startParsed = DateTime.Now.AddMonths(-1);
                }
                start = startParsed;

                if (!DateTime.TryParseExact(endDate, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime endParsed))
                {
                    endParsed = DateTime.Now;
                }
                end = endParsed;



                var fairDataWithDates = (from uploadFile in _context.UploadsFile
                                         join fair in _context.FairData
                                         on uploadFile.FAIR_ID equals fair.FAIR_ID
                                         where uploadFile.FLAG_DEL == "0" 
                                         select new
                                         {
                                             fair.FAIR_ID,
                                             fair.FAIR_DESC,
                                             fair.FAIR_START_DATE,
                                             fair.FAIR_END_DATE
                                         }).ToList();

                if (start.HasValue && end.HasValue)
                {
                    fairDataWithDates = fairDataWithDates
                        .Where(f => f.FAIR_START_DATE >= start.Value && f.FAIR_END_DATE <= end.Value)
                        .ToList();
                }
                else if (start.HasValue)
                {
                    fairDataWithDates = fairDataWithDates.Where(f => f.FAIR_START_DATE >= start.Value).ToList();
                }
                else if (end.HasValue)
                {
                    fairDataWithDates = fairDataWithDates.Where(f => f.FAIR_END_DATE <= end.Value).ToList();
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

                var importBooks = _context.ImportFiles
                    .Where(f => f.FLAG_DEL == "0" && (!fairId.HasValue || f.FAIR_ID == fairId) && f.FILE_STATUS != "E")
                    .Join(_context.FairData,
                        i => i.FAIR_ID,
                        f => f.FAIR_ID,
                        (i, f) => new { File = i, Fair = f })
                    .Where(x => x.Fair.FAIR_START_DATE >= start && x.Fair.FAIR_END_DATE <= end )
                    .Select(x => new
                    {
                        BookNo = (x.File.BOOK_NO ?? "").Trim().ToLower(),
                        StepId = x.File.STEP_ID ?? 0
                    });

                var uploadBooks = _context.UploadsFile
                    .Where(f => f.FLAG_DEL == "0" && (!fairId.HasValue || f.FAIR_ID == fairId) && f.FILE_STATUS != "E")
                    .Join(_context.FairData,
                        u => u.FAIR_ID,
                        f => f.FAIR_ID,
                        (u, f) => new { File = u, Fair = f })
                    .Where(x => x.Fair.FAIR_START_DATE >= start && x.Fair.FAIR_END_DATE <= end)
                    .Select(x => new
                    {
                        BookNo = (x.File.BOOK_NO ?? "").Trim().ToLower(),
                        StepId = x.File.STEP_ID ?? 0
                    });

                var allBooks = importBooks
                    .Concat(uploadBooks)
                    .Where(b => !string.IsNullOrEmpty(b.BookNo))
                    .Distinct()
                    .ToList();

                ViewBag.TotalBook = allBooks
                    .Select(b => b.BookNo)
                    .Distinct()
                    .Count();

                ViewBag.TotalBookImport = allBooks
                    .Where(b => b.StepId == 10)
                    .Select(b => b.BookNo)
                    .Distinct()
                    .Count();

                ViewBag.TotalBookApproved = allBooks
                    .Where(b => b.StepId == 20)
                    .Select(b => b.BookNo)
                    .Distinct()
                    .Count();

                ViewBag.TotalBookSAP = allBooks
                    .Where(b => b.StepId == 30)
                    .Select(b => b.BookNo)
                    .Distinct()
                    .Count();
                
                var customers = _dbcontext.MasCust
   .Where(c => c.FLAG_STATUS == "A")
   .Select(c => new { c.CUST_ID, c.CUST_NAME })
   .ToList();
                var statementcode = _dbcontext.MasFair
              .Where(c => c.FLAG_STATUS == "A")
              .Select(c => new { c.FAIR_CODE, c.FAIR_NAME })
              .ToList();
                var uploads = (
                    from f in _context.UploadsFile
                    where f.FLAG_DEL == "0" && (!fairId.HasValue || f.FAIR_ID == fairId) && f.FILE_STATUS != "E"
                    join fair in _context.FairData on f.FAIR_ID equals fair.FAIR_ID into fairGroup
                    from fair in fairGroup.DefaultIfEmpty()
                    join emp in _context.UsersName on f.CREATED_BY equals emp.EMP_ID into empGroup
                    from emp in empGroup.DefaultIfEmpty()
                    select new { f, fair, emp }
                ).ToList();

                
                var imports = (
                    from f in _context.ImportFiles
                    where f.FLAG_DEL == "0" && (!fairId.HasValue || f.FAIR_ID == fairId) && f.FILE_STATUS != "E"    
                    join fair in _context.FairData on f.FAIR_ID equals fair.FAIR_ID into fairGroup
                    from fair in fairGroup.DefaultIfEmpty()
                    join emp in _context.UsersName on f.CREATED_BY equals emp.EMP_ID into empGroup
                    from emp in empGroup.DefaultIfEmpty()
                    select new { f, fair, emp }
                ).ToList();

               
                var fairDataTable = uploads
                    .Select(x => new FairDataDTO
                    {
                        FILE_ID = x.f.FILE_ID,
                        FAIR_ID = x.f.FAIR_ID ?? 0,
                        FILE_NAME = x.f.FILE_NAME ?? "-",
                        FAIR_STATEMENT_CODE = statementcode.FirstOrDefault(c => c.FAIR_CODE.Trim().ToLower() == (x.f.FAIR_STATEMENT_CODE ?? "").Trim().ToLower()) is var sc && sc != null ? $"{sc.FAIR_CODE} - {sc.FAIR_NAME}" : x.f.FAIR_STATEMENT_CODE ?? "-",
                        CUST_NAME = customers.FirstOrDefault(c => c.CUST_ID == x.f.CUSTID) is var cust && cust != null
                        ? $"{x.f.CUSTID} - {cust.CUST_NAME}"
                        : x.f.CUSTID ?? "-",
                        APPROVED_BY = x.emp != null ? $"{x.f.APPROVED_BY} - {x.emp.EMP_NAME} {x.emp.EMP_SURNAME}" : x.f.APPROVED_BY,
                        APPROVED_ON = x.f.APPROVED_ON,
                        BOOK_ID = x.f.BOOK_NO ?? "-",
                        CREATED_BY = x.emp != null ? $"{x.f.CREATED_BY} - {x.emp.EMP_NAME} {x.emp.EMP_SURNAME}" : x.f.CREATED_BY,
                        CREATED_ON = x.f.CREATED_ON,
                        BILL_DATE = x.f.BILL_DATE,
                        STEP_ID = x.f.STEP_ID,
                        FAIR_DESC = x.fair != null ? x.fair.FAIR_DESC ?? "-" : "-"
                    })
                    .Union(imports.Select(x => new FairDataDTO
                    {
                        FILE_ID = x.f.FILE_ID,
                        FAIR_ID = x.f.FAIR_ID ?? 0,
                        FILE_NAME = x.f.FILE_NAME ?? "-",
                        FAIR_STATEMENT_CODE = statementcode.FirstOrDefault(c => c.FAIR_CODE.Trim().ToLower() == (x.f.FAIR_STATEMENT_CODE ?? "").Trim().ToLower()) is var sc && sc != null ? $"{sc.FAIR_CODE} - {sc.FAIR_NAME}" : x.f.FAIR_STATEMENT_CODE ?? "-",
                        CUST_NAME = customers.FirstOrDefault(c => c.CUST_ID == x.f.CUSTID) is var cust && cust != null ? $"{x.f.CUSTID} - {cust.CUST_NAME}" : x.f.CUSTID ?? "-",
                        BOOK_ID = x.f.BOOK_NO ?? "-",
                        CREATED_BY = x.emp != null ? $"{x.f.CREATED_BY} - {x.emp.EMP_NAME} {x.emp.EMP_SURNAME}" : x.f.CREATED_BY,
                        CREATED_ON = x.f.CREATED_ON,
                        BILL_DATE = x.f.BILL_DATE,
                        STEP_ID = x.f.STEP_ID ?? 0,
                        FAIR_DESC = x.fair != null ? x.fair.FAIR_DESC ?? "-" : "-"
                    }))
                    .ToList();


                UploadFairData response = new UploadFairData
                {
                    selectFairItems = fairs,
                    SelectFairId = fairId,
                    FairData = fairDataTable
                };

                ViewBag.StartDate = startDate;
                ViewBag.EndDate = endDate;
                ViewBag.SelectedFairDesc = fairDesc;
                  ViewBag.SelectedFairId = selectedFairId;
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
                if (string.IsNullOrEmpty(fileType))
                {
                    return BadRequest("File type is required.");
                }

                var file = _context.UploadsFile.FirstOrDefault(f => f.FILE_ID == fileId);
                var files = _context.ImportFiles.FirstOrDefault(f => f.FILE_ID == fileId);

                if (file == null && files == null)
                {
                    return NotFound("File not found.");
                }

                var bookId = file?.BOOK_NO ?? files?.BOOK_NO;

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

                        model.ImportTempTotalFile = _context.ImportTempTotalFile
                            .Join(_context.ImportFiles,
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

                        model.ImportTempOrderFile = _context.ImportTempOrderFile
                            .Join(_context.ImportFiles,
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

                        model.ImportTempTaxFile = _context.ImportTempTaxFile
                            .Join(_context.ImportFiles,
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