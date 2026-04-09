using System.Data;
using System.Globalization;
using System.Security.Policy;
using System.Text;
using System.Text;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.Presentation;
using FairControlManagement.DTO;
using FairControlManagement.Interfaces;
using FairControlManagement.Models;
using FairControlManagement.Services;
using HtmlAgilityPack;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.Web.CodeGenerators.Mvc.Templates.BlazorIdentity.Pages.Manage;
using Newtonsoft.Json;


namespace FairControlManagement.Controllers
{
    public class DownloadController : Controller
    {
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<DownloadController> _logger;
        private readonly fairdatabaseContext _context;
        private readonly fairexpensedatabaseContext _dbcontext;
        private readonly AuthenServices _authenService;
        private readonly LoadDataServices _loadDataServices;
        private readonly SapFairPrintService _sapFairPrintService;
        private readonly IDownloadServices _downloadServices;
        private readonly IFairStatementServices _fairstatementServices;
        private readonly IFairPrintServices _fairPrintServices;
        private readonly IShortageMatchingServices _shortageMatchingServices;


        public DownloadController(ILogger<DownloadController> logger, fairdatabaseContext context, fairexpensedatabaseContext dbcontext,AuthenServices authenService, LoadDataServices loadDataServices, IWebHostEnvironment env, SapFairPrintService sapFairPrintService, IDownloadServices downloadServices, IFairStatementServices fairstatementServices, IFairPrintServices fairPrintServices, IShortageMatchingServices shortageMatchingServices)
        {
            _env = env;
            _context = context;
            _logger = logger;
            _dbcontext = dbcontext;
            _authenService = authenService;
            _loadDataServices = loadDataServices;
            _sapFairPrintService = sapFairPrintService;
            _downloadServices = downloadServices;
            _fairstatementServices = fairstatementServices;
            _fairPrintServices = fairPrintServices;
            _shortageMatchingServices = shortageMatchingServices;
        }
        public ActionResult Index()
        {
            var userProfile = HttpContext.Session.GetString("UserProfile");
            if (string.IsNullOrEmpty(userProfile))
                return RedirectToAction("Index", "Login");

            string selectedRole = HttpContext.Session.GetString("SelectedRole");
            if (string.IsNullOrEmpty(selectedRole) || !(selectedRole == "1" || selectedRole == "9"))
            {
                HttpContext.Session.Remove("SelectedRole");
                HttpContext.Session.Remove("SelectedRoleName");
                return RedirectToAction("Index", "Role");
            }

            DateTime startDate = DateTime.Now.AddDays(-1).Date;
            DateTime endDate = DateTime.Now;

            var fairs = _downloadServices.GetFairList(startDate, endDate);

            UploadFairData response = new UploadFairData
            {
                selectFairItems = fairs
            };

            ViewBag.StartDate = startDate.ToString("dd/MM/yyyy");
            ViewBag.EndDate = endDate.ToString("dd/MM/yyyy");
            ViewBag.FairList = fairs;

            return View("Index", response);
        }


        public IActionResult Search(DateTime? startDate = null, DateTime? endDate = null, string fairStatementCode = "")
        {
            var empId = HttpContext.Session.GetString("EMP_ID");

            if (string.IsNullOrEmpty(empId))
            {

                return RedirectToAction("Index", "Login");
            }
            try
            {
                var fairs = _downloadServices.SearchFairList(startDate, endDate);

                UploadFairData response = new UploadFairData
                {
                    selectFairItems = fairs
                };

                ViewBag.FairList = fairs;
                ViewBag.StartDate = startDate?.ToString("dd/MM/yyyy");
                ViewBag.EndDate = endDate?.ToString("dd/MM/yyyy");
                ViewBag.SelectedFairCode = fairStatementCode;

                return View("Index", response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in Search action");
                TempData["ErrorMessage"] = "เกิดข้อผิดพลาดในการค้นหาข้อมูล";
                return RedirectToAction("Index");
            }
        }

        [HttpGet]
        public IActionResult SelectFairStatementCode(int fairId, string fairStatementCode, string startDate, string endDate)
        {
            var empId = HttpContext.Session.GetString("EMP_ID");

            if (string.IsNullOrEmpty(empId))
            {

                return RedirectToAction("Index", "Login");
            }
            try
            {
                var response = _fairstatementServices.GetFairStatementData(
                    fairId,
                    fairStatementCode,
                    startDate,
                    endDate);

                ViewBag.StartDate = startDate;
                ViewBag.EndDate = endDate;
                ViewBag.SelectedFairCode = fairStatementCode;

                return View("Index", response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in SelectFairStatementCode action");
                TempData["ErrorMessage"] = "เกิดข้อผิดพลาดในการเลือก Fair Statement";
                return RedirectToAction("Index");
            }
        }

        [HttpPost]
        public async Task<IActionResult> DownloadFiles(string SaveForm, string[] selectedFairId)
        {
            var empId = HttpContext.Session.GetString("EMP_ID");
            if (string.IsNullOrEmpty(empId))
            {

                return RedirectToAction("Index", "Login");
            }
            string url = HttpContext.Request.Path;
            string ip = HttpContext.Connection.RemoteIpAddress?.ToString();

            try
            {
                var result = await _fairPrintServices.DownloadAndSaveAsync(selectedFairId, empId, ip, url);

                if (!result.IsSuccess)
                {
                    if (result.ErrorType == "SUM_ERROR")
                    {
                        TempData["ErrorMessage"] = result.ErrorMessage;
                        return RedirectToAction("Index");
                    }

                    if (result.IsTableError)
                    {
                        HttpContext.Session.SetString("ERROR_TABLE_HTML", result.ErrorTableHtml);
                        HttpContext.Session.SetString("ERROR_FAIR_CODE",result.FairStatementCode);

                        TempData["HasErrorTable"] = true;

                        return RedirectToAction("Index");
                    }

                    if (result.IsMessageError)
                    {
                        TempData["ErrorMessage"] = result.ErrorMessage;
                        return RedirectToAction("Index");
                    }
                }


                var downloadFileUrls = new List<string>();
                string exportDir = Path.Combine(_env.WebRootPath, "TempFiles");
                Directory.CreateDirectory(exportDir);

                var allFiles = result.GeneratedFilePathsTemp
                    .Concat(result.GeneratedFilePathsTax)
                    .Concat(result.SummaryFilePaths);

                foreach (var file in allFiles)
                {

                    file.Stream.Position = 0;

                    string filePath = Path.Combine(exportDir, file.FileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write))
                    {
                        await file.Stream.CopyToAsync(fileStream);
                    }

                    string fileUrl = Url.Content($"~/TempFiles/{file.FileName}");
                    downloadFileUrls.Add(fileUrl);
                }

                await _fairPrintServices.LogDownloadAsync(result.UpdatedOrderDetails, result.FairsIds, empId, url, ip);

                TempData["DownloadFiles"] = string.Join(",", downloadFileUrls);
                TempData["SaveSuccess"] = "Download files successfully!";

                return RedirectToAction("Index");
            }

            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while saving fairStatementCode (FairCode: {FairCode})", selectedFairId);
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction("Index");
            }

        }

        [HttpPost]
        public IActionResult ExportErrorTableToExcel()
        {
            var empId = HttpContext.Session.GetString("EMP_ID");

            if (string.IsNullOrEmpty(empId))
            {

                return RedirectToAction("Index", "Login");
            }
            try
            {
                var htmlTable = HttpContext.Session.GetString("ERROR_TABLE_HTML");
                var fairCode = HttpContext.Session.GetString("ERROR_FAIR_CODE") ?? "FAIR";

                if (string.IsNullOrEmpty(htmlTable))
                {
                    TempData["ErrorMessage"] = "ไม่มีข้อมูล ErrorTable สำหรับ Export";
                    return RedirectToAction("Index");
                }

                var fileBytes = _downloadServices.ExportErrorTableToExcel(htmlTable, fairCode);
                return File(fileBytes,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"{fairCode}_{DateTime.Now:ddMMyyyy}.xlsx");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting ErrorTable to Excel");
                TempData["ErrorMessage"] = "เกิดข้อผิดพลาดในการ Export Excel";
                return RedirectToAction("Index");
            }
        }


        [HttpPost]
        public IActionResult ClearErrorData()
        {
            HttpContext.Session.Remove("ERROR_TABLE_HTML");
            HttpContext.Session.Remove("ERROR_FAIR_CODE");

            TempData.Remove("HasErrorTable");
            TempData.Remove("ErrorMessage");

            return Ok();
        }


    }
}
