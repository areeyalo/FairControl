using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Azure;
using DocumentFormat.OpenXml.Bibliography;
using FairControlManagement.DTO;
using FairControlManagement.Interfaces;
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
        private readonly ITrackStatusServices _trackStatusServices;

        public StatusController(ILogger<StatusController> logger, fairdatabaseContext context,fairexpensedatabaseContext dbcontext, IWebHostEnvironment env, LogServices logService, AuthenServices authenService, ITrackStatusServices trackStatusServices)
        {
            _env = env;
            _logger = logger;
            _context = context;
            _dbcontext = dbcontext;
            _authenService = authenService;
            _logService = logService;
            _trackStatusServices = trackStatusServices;
        }

        public IActionResult Index()
        {
            try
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
                    ? Newtonsoft.Json.JsonConvert.DeserializeObject<List<int>>(rolesJson)
                    : new List<int>();

                if (!(roleIds.Contains(1) || roleIds.Contains(9) || roleIds.Contains(4)))
                    return RedirectToAction("Index", "Login");

                var startDate = DateTime.Now.AddMonths(-1);
                var endDate = DateTime.Now;

                var fairs = _trackStatusServices.GetFairs(startDate, endDate);

                int totalSUM_QTY, totalNEW_TOTAL_BILL;
                decimal totalSUM_NEW_VAT_AMT, totalSUM_NEW_NET_PRICE_EXCVAT, totalSUM_NETPRICE_INCVAT;

                var fairDataTable = _trackStatusServices.GetFairData(
                    startDate,
                    endDate,
                    out totalSUM_QTY,
                    out totalSUM_NEW_VAT_AMT,
                    out totalSUM_NEW_NET_PRICE_EXCVAT,
                    out totalSUM_NETPRICE_INCVAT,
                    out totalNEW_TOTAL_BILL
                );

                //sum total
                ViewBag.TotalSUM_QTY = totalSUM_QTY;
                ViewBag.TotalSUM_NEW_VAT_AMT = totalSUM_NEW_VAT_AMT;
                ViewBag.TotalSUM_NEW_NET_PRICE_EXCVAT = totalSUM_NEW_NET_PRICE_EXCVAT;
                ViewBag.TotalSUM_NETPRICE_INCVAT = totalSUM_NETPRICE_INCVAT;
                ViewBag.TotalNEW_TOTAL_BILL = totalNEW_TOTAL_BILL;

                ViewBag.TotalBook = _trackStatusServices.GetTotalBookIndex(startDate, endDate);
                ViewBag.TotalBookImport = _trackStatusServices.GetTotalBookImportIndex(startDate, endDate);
                ViewBag.TotalBookApproved = _trackStatusServices.GetTotalBookApprovedIndex(startDate, endDate);

                UploadFairData response = new UploadFairData
                {
                    selectFairItems = fairs,
                    FairData = fairDataTable
                };

                return View(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading Index page");
  
                UploadFairData response = new UploadFairData
                {
                    selectFairItems = new List<SelectListItem>(),
                    FairData = new List<FairDataDTO>()
                };

                return View(response);
            }
        }


        [HttpGet]
        public IActionResult SearchFairDate(DateTime? startDate = null, DateTime? endDate = null, string fairDesc = "")
        {
            var empId = HttpContext.Session.GetString("EMP_ID");

            if (string.IsNullOrEmpty(empId))
            {

                return RedirectToAction("Index", "Login");
            }
            try
            {
                var fairs = _trackStatusServices.GetFairs(startDate, endDate, fairDesc);

                UploadFairData response = new UploadFairData
                {
                    selectFairItems = fairs
                };

                ViewBag.TotalBook = 0;
                ViewBag.TotalBookImport = 0;
                ViewBag.TotalBookApproved = 0;
                ViewBag.TotalBookRejected = 0;

                ViewBag.FairList = fairs;
                ViewBag.StartDate = startDate?.ToString("dd/MM/yyyy");
                ViewBag.EndDate = endDate?.ToString("dd/MM/yyyy");
                ViewBag.SelectedFairDesc = fairDesc;
                ViewBag.SelectedFairDate = startDate.HasValue || endDate.HasValue;

                return View("Index", response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in SearchFairDate");

               
                UploadFairData response = new UploadFairData
                {
                    selectFairItems = new List<SelectListItem>()
                };

                return View("Index", response);
            }
        }

        [HttpGet]
        public IActionResult SearchBillDate(DateTime? billStart = null, DateTime? billEnd = null, string fairDesc = "")
        {
            var empId = HttpContext.Session.GetString("EMP_ID");

            if (string.IsNullOrEmpty(empId))
            {

                return RedirectToAction("Index", "Login");
            }
            try
            {
                var fairs = _trackStatusServices.GetFairsByBillDate(billStart, billEnd, fairDesc);

                UploadFairData response = new UploadFairData
                {
                    selectFairItems = fairs
                };

                ViewBag.TotalBook = 0;
                ViewBag.TotalBookImport = 0;
                ViewBag.TotalBookApproved = 0;
                ViewBag.TotalBookRejected = 0;

                ViewBag.FairList = fairs;
                ViewBag.billStart = billStart?.ToString("dd/MM/yyyy");
                ViewBag.billEnd = billEnd?.ToString("dd/MM/yyyy");
                ViewBag.SelectedFairDesc = fairDesc;
                ViewBag.SelectedBillDate = billStart.HasValue || billEnd.HasValue;

                return View("Index", response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in SearchBillDate");

                UploadFairData response = new UploadFairData
                {
                    selectFairItems = new List<SelectListItem>()
                };

                return View("Index", response);
            }
        }

        public ActionResult SelectFairData(List<int> fairIds, string startDate = null, string endDate = null, string billStart = null, string billEnd = null, string fairDesc = "", bool selectedBillDate = false, bool selectedFairDate = false)
        {
            var empId = HttpContext.Session.GetString("EMP_ID");

            if (string.IsNullOrEmpty(empId))
            {

                return RedirectToAction("Index", "Login");
            }
            try
            {
                int totalSUM_QTY, totalNEW_TOTAL_BILL;
                decimal totalSUM_NEW_VAT_AMT, totalSUM_NEW_NET_PRICE_EXCVAT, totalSUM_NETPRICE_INCVAT;

                var response = _trackStatusServices.SelectFairData(
                    fairIds, startDate, endDate, billStart, billEnd, fairDesc, selectedBillDate, selectedFairDate, out totalSUM_QTY,out totalSUM_NEW_VAT_AMT,out totalSUM_NEW_NET_PRICE_EXCVAT,
                    out totalSUM_NETPRICE_INCVAT,
                    out totalNEW_TOTAL_BILL);

                ViewBag.TotalBook = response.TotalBook;
                ViewBag.TotalBookImport = response.TotalBookImport;
                ViewBag.TotalBookApproved = response.TotalBookApproved;
                ViewBag.SelectedBillDate = response.SelectedBillDate;
                ViewBag.SelectedFairDate = response.SelectedFairDate;
                ViewBag.StartDate = startDate;
                ViewBag.EndDate = endDate;
                ViewBag.billStart = billStart;
                ViewBag.billEnd = billEnd;
                ViewBag.SelectedFairDesc = fairDesc;
                ViewBag.SelectedFairIds = fairIds;

                //sum total
                ViewBag.TotalSUM_QTY = totalSUM_QTY;
                ViewBag.TotalSUM_NEW_VAT_AMT = totalSUM_NEW_VAT_AMT;
                ViewBag.TotalSUM_NEW_NET_PRICE_EXCVAT = totalSUM_NEW_NET_PRICE_EXCVAT;
                ViewBag.TotalSUM_NETPRICE_INCVAT = totalSUM_NETPRICE_INCVAT;
                ViewBag.TotalNEW_TOTAL_BILL = totalNEW_TOTAL_BILL;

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
                    return BadRequest("File type is required.");

                var model = _trackStatusServices.GetFileDetail(fileId, fileType);

                return PartialView("FileDetailTable", model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading file details");
                return PartialView("FileDetailTable", new UploadFairData { CurrentFileType = fileType?.ToUpper() });
            }
        }


        public ActionResult FilterByStatus(int? status, List<int> fairIds, string startDate = null, string endDate = null,
         string billStart = null, string billEnd = null, string fairDesc = "",
         bool selectedBillDate = false, bool selectedFairDate = false)
        {
            var empId = HttpContext.Session.GetString("EMP_ID");

            if (string.IsNullOrEmpty(empId))
            {

                return RedirectToAction("Index", "Login");
            }

            if (string.IsNullOrEmpty(startDate))
                startDate = DateTime.Now.AddMonths(-1).ToString("dd/MM/yyyy");
            if (string.IsNullOrEmpty(endDate))
                endDate = DateTime.Now.ToString("dd/MM/yyyy");

            int totalSUM_QTY, totalNEW_TOTAL_BILL;
            decimal totalSUM_NEW_VAT_AMT, totalSUM_NEW_NET_PRICE_EXCVAT, totalSUM_NETPRICE_INCVAT;

            var data = _trackStatusServices.SelectFairData(fairIds, startDate, endDate, billStart, billEnd, fairDesc, selectedBillDate, selectedFairDate, out totalSUM_QTY, out totalSUM_NEW_VAT_AMT, out totalSUM_NEW_NET_PRICE_EXCVAT,
                    out totalSUM_NETPRICE_INCVAT,
                    out totalNEW_TOTAL_BILL);

          
            data = _trackStatusServices.FilterFairDataByStatus(data, status, fairIds);


            ViewBag.TotalBook = data.TotalBook;
            ViewBag.TotalBookImport = data.TotalBookImport;
            ViewBag.TotalBookApproved = data.TotalBookApproved;

            ViewBag.StartDate = startDate;
            ViewBag.EndDate = endDate;
            ViewBag.billStart = billStart;
            ViewBag.billEnd = billEnd;
            ViewBag.SelectedBillDate = selectedBillDate;
            ViewBag.SelectedFairDate = selectedFairDate;
            ViewBag.SelectedStatus = status;
            ViewBag.SelectedFairIds = fairIds;
            ViewBag.FairList = data.selectFairItems;

            //sum total 
            ViewBag.TotalSUM_QTY = data.FairData.Sum(x => x.SUM_QTY);
            ViewBag.TotalSUM_NEW_VAT_AMT = data.FairData.Sum(x => x.SUM_NEW_VAT_AMT);
            ViewBag.TotalSUM_NEW_NET_PRICE_EXCVAT = data.FairData.Sum(x => x.SUM_NEW_NET_PRICE_EXCVAT);
            ViewBag.TotalSUM_NETPRICE_INCVAT = data.FairData.Sum(x => x.SUM_NETPRICE_INCVAT);
            ViewBag.TotalNEW_TOTAL_BILL = data.FairData.Sum(x => x.NEW_TOTAL_BILL);


            return View("Index", data);
        }

        [HttpGet]
        public IActionResult ExportSummaryTableToExcel(int? status, List<int> fairIds, string startDate, string endDate, string billStart, string billEnd, string fairDesc, bool selectedBillDate, bool selectedFairDate)
        {
            var empId = HttpContext.Session.GetString("EMP_ID");

            if (string.IsNullOrEmpty(empId))
            {

                return RedirectToAction("Index", "Login");
            }
            try
            {
                int totalSUM_QTY, totalNEW_TOTAL_BILL;
                decimal totalSUM_NEW_VAT_AMT, totalSUM_NEW_NET_PRICE_EXCVAT, totalSUM_NETPRICE_INCVAT;
                List<FairDataDTO> exportData;

                bool hasIds = fairIds != null && fairIds.Count > 0;
                bool hasFairDate = !string.IsNullOrWhiteSpace(startDate) && !string.IsNullOrWhiteSpace(endDate);
                bool hasBillDate = !string.IsNullOrWhiteSpace(billStart) && !string.IsNullOrWhiteSpace(billEnd);
                bool hasDesc = !string.IsNullOrWhiteSpace(fairDesc);

                bool isFiltering = hasIds || (hasFairDate && selectedFairDate) || (hasBillDate && selectedBillDate) || hasDesc;

                if (!isFiltering)
                {
                    var defStart = DateTime.Now.AddMonths(-1);
                    var defEnd = DateTime.Now;

                    exportData = _trackStatusServices.GetFairData(
                        defStart, defEnd,
                        out totalSUM_QTY, out totalSUM_NEW_VAT_AMT, out totalSUM_NEW_NET_PRICE_EXCVAT,
                        out totalSUM_NETPRICE_INCVAT, out totalNEW_TOTAL_BILL);
                }
                else
                {
                    var response = _trackStatusServices.SelectFairData(
                        fairIds, startDate, endDate, billStart, billEnd, fairDesc, selectedBillDate, selectedFairDate,
                        out totalSUM_QTY, out totalSUM_NEW_VAT_AMT, out totalSUM_NEW_NET_PRICE_EXCVAT,
                        out totalSUM_NETPRICE_INCVAT, out totalNEW_TOTAL_BILL);

                  
                    if (status.HasValue)
                    {
                        var filteredResponse = _trackStatusServices.FilterFairDataByStatus(response, status, fairIds);
                        exportData = filteredResponse.FairData;

                       
                        totalSUM_QTY = (int)exportData.Sum(x => x.SUM_QTY ?? 0);
                        totalSUM_NEW_VAT_AMT = exportData.Sum(x => x.SUM_NEW_VAT_AMT ?? 0);
                        totalSUM_NEW_NET_PRICE_EXCVAT = exportData.Sum(x => x.SUM_NEW_NET_PRICE_EXCVAT ?? 0);
                        totalSUM_NETPRICE_INCVAT = exportData.Sum(x => x.SUM_NETPRICE_INCVAT ?? 0);
                        totalNEW_TOTAL_BILL = (int)exportData.Sum(x => x.NEW_TOTAL_BILL ?? 0);
                    }
                    else
                    {
                        exportData = response.FairData;
                    }

                }

                if (exportData == null || !exportData.Any())
                {
                    TempData["ErrorMessage"] = "ไม่พบข้อมูลสำหรับ Export";
                    return RedirectToAction("Index");
                }

                var fileBytes = _trackStatusServices.ExportSummaryDataToExcel(
                    exportData, totalSUM_QTY, totalSUM_NEW_VAT_AMT,
                    totalSUM_NEW_NET_PRICE_EXCVAT, totalSUM_NETPRICE_INCVAT, totalNEW_TOTAL_BILL);

                return File(fileBytes,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"FairSummary_{DateTime.Now:ddMMyyyy}.xlsx");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Export Summary Excel Error");
                TempData["ErrorMessage"] = "เกิดข้อผิดพลาดในการส่งออกข้อมูล";
                return RedirectToAction("Index");
            }
        }

        [HttpGet]
        public async Task<IActionResult> ExportDatailTableToExcel(int? status, List<int> fairIds, string startDate, string endDate, string billStart, string billEnd, string fairDesc, bool selectedBillDate, bool selectedFairDate)
        {
            var empId = HttpContext.Session.GetString("EMP_ID");

            if (string.IsNullOrEmpty(empId))
            {

                return RedirectToAction("Index", "Login");
            }
            try
            {
                List<FairDataDTO> exportData;

   
                bool hasIds = fairIds != null && fairIds.Count > 0;
                bool hasFairDate = !string.IsNullOrWhiteSpace(startDate) && !string.IsNullOrWhiteSpace(endDate);
                bool hasBillDate = !string.IsNullOrWhiteSpace(billStart) && !string.IsNullOrWhiteSpace(billEnd);
                bool hasDesc = !string.IsNullOrWhiteSpace(fairDesc);

                bool isFiltering = hasIds || (hasFairDate && selectedFairDate) || (hasBillDate && selectedBillDate) || hasDesc;

                if (!isFiltering)
                {
                    
                    var defStart = DateTime.Now.AddMonths(-1).ToString("dd/MM/yyyy");
                    var defEnd = DateTime.Now.ToString("dd/MM/yyyy");

                   
                    exportData = await _trackStatusServices.GetExportDataAsync(
                        null, defStart, defEnd, null, null, null, false, true);
                }
                else
                {
                   
                    exportData = await _trackStatusServices.GetExportDataAsync(
                        fairIds, startDate, endDate, billStart, billEnd, fairDesc, selectedBillDate, selectedFairDate);
                }

          
                if (status.HasValue)
                {
                    exportData = exportData.Where(x => x.STEP_ID == status).ToList();
                }

             
                if (exportData == null || !exportData.Any())
                {
                    TempData["ErrorMessage"] = "ไม่พบข้อมูลสำหรับ Export";
                    return RedirectToAction("Index");
                }

          
                var fileBytes = _trackStatusServices.ExportDetailDataToExcel(exportData);

                return File(fileBytes,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"FairDetail_{DateTime.Now:ddMMyyyy}.xlsx");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Export Detail Excel Error");
                TempData["ErrorMessage"] = "เกิดข้อผิดพลาดในการส่งออกข้อมูล";
                return RedirectToAction("Index");
            }
        }
    }
}