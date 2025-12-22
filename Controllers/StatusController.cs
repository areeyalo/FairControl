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

        public ActionResult SelectFairData(int? fairId, string startDate = null, string endDate = null, string billStart = null, string billEnd = null, string fairDesc = "", bool selectedBillDate = false, bool selectedFairDate = false)
        {
            try
            {
                int totalSUM_QTY, totalNEW_TOTAL_BILL;
                decimal totalSUM_NEW_VAT_AMT, totalSUM_NEW_NET_PRICE_EXCVAT, totalSUM_NETPRICE_INCVAT;

                var response = _trackStatusServices.SelectFairData(
                    fairId, startDate, endDate, billStart, billEnd, fairDesc, selectedBillDate, selectedFairDate, out totalSUM_QTY,out totalSUM_NEW_VAT_AMT,out totalSUM_NEW_NET_PRICE_EXCVAT,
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
                ViewBag.SelectedFairId = fairId;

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


        public ActionResult FilterByStatus(int? status, int fairId, string startDate = null, string endDate = null,
         string billStart = null, string billEnd = null, string fairDesc = "",
         bool selectedBillDate = false, bool selectedFairDate = false)
        {
            if (string.IsNullOrEmpty(startDate))
                startDate = DateTime.Now.AddMonths(-1).ToString("dd/MM/yyyy");
            if (string.IsNullOrEmpty(endDate))
                endDate = DateTime.Now.ToString("dd/MM/yyyy");

            int totalSUM_QTY, totalNEW_TOTAL_BILL;
            decimal totalSUM_NEW_VAT_AMT, totalSUM_NEW_NET_PRICE_EXCVAT, totalSUM_NETPRICE_INCVAT;

            var data = _trackStatusServices.SelectFairData(fairId, startDate, endDate, billStart, billEnd, fairDesc, selectedBillDate, selectedFairDate, out totalSUM_QTY, out totalSUM_NEW_VAT_AMT, out totalSUM_NEW_NET_PRICE_EXCVAT,
                    out totalSUM_NETPRICE_INCVAT,
                    out totalNEW_TOTAL_BILL);

          
            data = _trackStatusServices.FilterFairDataByStatus(data, status, fairId);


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
            ViewBag.SelectedFairId = fairId;
            ViewBag.FairList = data.selectFairItems;

            //sum total 
            ViewBag.TotalSUM_QTY = data.FairData.Sum(x => x.SUM_QTY);
            ViewBag.TotalSUM_NEW_VAT_AMT = data.FairData.Sum(x => x.SUM_NEW_VAT_AMT);
            ViewBag.TotalSUM_NEW_NET_PRICE_EXCVAT = data.FairData.Sum(x => x.SUM_NEW_NET_PRICE_EXCVAT);
            ViewBag.TotalSUM_NETPRICE_INCVAT = data.FairData.Sum(x => x.SUM_NETPRICE_INCVAT);
            ViewBag.TotalNEW_TOTAL_BILL = data.FairData.Sum(x => x.NEW_TOTAL_BILL);


            return View("Index", data);
        }
    }

}