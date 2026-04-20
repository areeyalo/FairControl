using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using FairControlManagement.DTO;
using FairControlManagement.Interfaces;
using FairControlManagement.Models;
using FairControlManagement.Repositories;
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
        private readonly IImportServices _importServices;
        private readonly IImportSaveServices _importSaveServices;
        private readonly IImportBookServices _importBookServices;

        public ImportController(ILogger<ImportController> logger, fairdatabaseContext context, fairexpensedatabaseContext dbcontext, LogServices logService, AuthenServices authenService, IWebHostEnvironment env,IImportServices importServices, IImportSaveServices importSaveServices, IImportBookServices importBookServices)
        {
            _env = env;
            _logger = logger;
            _context = context;
            _dbcontext = dbcontext;
            _authenService = authenService;
            _logService = logService;
            _importServices = importServices;
            _importSaveServices = importSaveServices;
            _importBookServices = importBookServices;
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

            string rolesJson = HttpContext.Session.GetString("Roles");
            List<int> roleIds = rolesJson != null ? JsonConvert.DeserializeObject<List<int>>(rolesJson) : new List<int>();


            var response = _importServices.LoadIndexPage(roleIds);
          
            ViewBag.FairList = response.selectFairItems;
            return View("Index", response);
        }

        [HttpGet]
        public IActionResult Search(DateTime? startDate = null, DateTime? endDate = null, string fairDesc = "")
        {
            var empId = HttpContext.Session.GetString("EMP_ID");

            if (string.IsNullOrEmpty(empId))
            {

                return RedirectToAction("Index", "Login");
            }
            try
            {
                var response = _importServices.SearchFair(startDate, endDate, fairDesc);
                ViewBag.FairList = response.selectFairItems;
                ViewBag.StartDate = startDate?.ToString("dd/MM/yyyy");
                ViewBag.EndDate = endDate?.ToString("dd/MM/yyyy");
                ViewBag.SelectedFairDesc = fairDesc;

                return View("Index", response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in Search action");
                TempData["ErrorMessage"] = "เกิดข้อผิดพลาดในการค้นหางานแฟร์";
                return RedirectToAction("Index");
            }
        }

        [HttpGet]
        public IActionResult GetFairHeadType(int fairId)
        {
            try
            {
                var type = _importServices.GetFairHeadType(fairId);
                if (type != null)
                    return Json(new { success = true, fairHeadType = type });

                return Json(new { success = false });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error in GetFairHeadType action for FairId={fairId}");
                return Json(new { success = false, message = "เกิดข้อผิดพลาด" });
            }
        }


        [HttpPost]
        public async Task<IActionResult> Import([FromForm] UploadFairData data)
        {
            var empId = HttpContext.Session.GetString("EMP_ID");
            var url = HttpContext.Request.Path;
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString();

            if (string.IsNullOrEmpty(empId))
            {
                return RedirectToAction("Index", "Login");
            }

            try
            {
               
                var result = await _importBookServices.ValidateUploadFilesAsync(data, empId, url, ip);

                if (result.HasWarning)
                {
                    ViewBag.WarningMessage = result.WarningMessage;
                    ViewBag.ShowUploadButton = result.ShowUploadButton;
                }

                ViewBag.FairList = result.SelectFairItems;

                return View("Index", result.UploadFairData);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in Import action");
                TempData["ErrorMessage"] = "เกิดข้อผิดพลาดในการอัปโหลดไฟล์";
                return RedirectToAction("Index");
            }
        }


        [HttpGet("GetFileStatus")]
        public JsonResult GetFileStatus()
        {
            try
            {
                var result = _importServices.GetFileStatus();
                return new JsonResult(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetFileStatus action");
                return new JsonResult(new { success = false, message = "เกิดข้อผิดพลาด" });
            }
        }


        private List<FairDataDTO> GetFairData()
        {
            try
            {
                return _importServices.GenerateFairData();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetFairData method");
                return new List<FairDataDTO>();
            }
        }

        public IActionResult GetFileDetail(int fileId)
        {
            try
            {
                var model = _importServices.GetFileDetail(fileId);
                if (model == null) return NotFound("File not found.");

                return PartialView("FileDetailTable", model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error in GetFileDetail action for FileId={fileId}");
                return StatusCode(500, "เกิดข้อผิดพลาดในการดึงข้อมูลไฟล์");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string bookNo)
        {
            var empId = HttpContext.Session.GetString("EMP_ID");
            string url = HttpContext.Request.Path;
            string ip = HttpContext.Connection.RemoteIpAddress?.ToString();

            if (string.IsNullOrEmpty(empId))
            {

                return RedirectToAction("Index", "Login");
            }

            try
            {
                bool result = await _importServices.DeleteBookAsync(bookNo, empId, url, ip);
                if (!result)
                {
                    TempData["ErrorMessage"] = "ไม่พบไฟล์หรือไม่สามารถลบได้";
                }
                else
                {
                    ViewBag.DeleteSuccess = "Delete Success!";
                    ViewBag.ShowUploadButton = true;
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "เกิดข้อผิดพลาด: " + ex.Message;
            }

           
            DateTime startDate = DateTime.Now.AddMonths(-1);
            DateTime endDate = DateTime.Now;

            var fairs = _importServices.GetFairListDate(startDate, endDate)
              .Select(f => new SelectListItem
              {
                  Value = f.FAIR_ID.ToString(),
                  Text = $"{f.FAIR_ID} - {f.FAIR_DESC} - ({f.FAIR_START_DATE:dd/MM/yyyy} - {f.FAIR_END_DATE:dd/MM/yyyy})"
              }).ToList();



            List<FairDataDTO> fairData = _importServices.GenerateFairData();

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
            var empId = HttpContext.Session.GetString("EMP_ID");
            string url = HttpContext.Request.Path;
            string ip = HttpContext.Connection.RemoteIpAddress?.ToString();

            if (string.IsNullOrEmpty(empId))
            {

                return RedirectToAction("Index", "Login");
            }
        
            try
            {
                var result = await _importSaveServices.SaveImportData(empId, url, ip);

                if (result.HasMisMatch)
                {
                    TempData["warningMessage"] = result.TempWarningMessage;
                    TempData["ShowUploadButton"] = result.TempShowUploadButton;
                    TempData["warningModal"] = true;

                    return RedirectToAction("Index");
                }

                if (result.ResponseData != null)
                {
                    ViewBag.TempFilesCountBefore = result.ResponseData.TempFilesCountBefore;
                    ViewBag.TempFilesCountAfter = result.ResponseData.TempFilesCountAfter;

                    ViewBag.TempTotalFilesCountBefore = result.ResponseData.TempTotalFilesCountBefore;
                    ViewBag.TempTotalFilesCountAfter = result.ResponseData.TempTotalFilesCountAfter;

                    ViewBag.TempOrderFilesCountBefore = result.ResponseData.TempOrderFilesCountBefore;
                    ViewBag.TempOrderFilesCountAfter = result.ResponseData.TempOrderFilesCountAfter;

                    ViewBag.TempTaxFilesCountBefore = result.ResponseData.TempTaxFilesCountBefore;
                    ViewBag.TempTaxFilesCountAfter = result.ResponseData.TempTaxFilesCountAfter;

                    ViewBag.SaveSuccess = result.ResponseData.SaveSuccessMessage;
                }

                ViewBag.ShowUploadButton = true;
                ViewBag.FairList = result.FairList;

                return View("Index", result.ResponseData);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in Save action");
                TempData["ErrorMessage"] = "เกิดข้อผิดพลาดในการบันทึกข้อมูล";
                return RedirectToAction("Index");
            }
        }
    }
}

