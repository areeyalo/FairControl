﻿using System.Globalization;
using FairControlManagement.DTO;
using FairControlManagement.Interfaces;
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
        private readonly IMasterDataServices _masterDataServices;
        private readonly IApprovedServices _approvedServices;
        public ApprovedController(ILogger<ApprovedController> logger, fairdatabaseContext context, fairexpensedatabaseContext dbcontext,IWebHostEnvironment env,AuthenServices authenService, IMasterDataServices masterDataServices, IApprovedServices approvedServices)
        {
            _env = env;
            _logger = logger;
            _context = context;
            _dbcontext = dbcontext;
            _authenService = authenService;
            _masterDataServices = masterDataServices;
            _approvedServices = approvedServices;
           
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                var userProfile = HttpContext.Session.GetString("UserProfile");
                if (string.IsNullOrEmpty(userProfile))
                    return RedirectToAction("Index", "Login");

                string selectedRole = HttpContext.Session.GetString("SelectedRole");
                if (string.IsNullOrEmpty(selectedRole) || (selectedRole != "1" && selectedRole != "4"))
                {
                    HttpContext.Session.Remove("SelectedRole");
                    HttpContext.Session.Remove("SelectedRoleName");
                    return RedirectToAction("Index", "Role");
                }

                var fairs = await _approvedServices.GetFairsAsync();

                ViewBag.TotalBill = "0";
                ViewBag.TotalQty = "0";
                ViewBag.TotalAmount = "0.00";
                ViewBag.TotalBillTax = "0";

                return View(new UploadFairData { selectFairItems = fairs });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in Index");
                return View(new UploadFairData { selectFairItems = new List<SelectListItem>() });
            }
        }

        public async Task<IActionResult> Search(DateTime? startDate = null, DateTime? endDate = null, string fairDesc = "")
        {
            var empId = HttpContext.Session.GetString("EMP_ID");

            if (string.IsNullOrEmpty(empId))
            {

                return RedirectToAction("Index", "Login");
            }
            var fairs = await _approvedServices.SearchFairsAsync(startDate, endDate, fairDesc);

            ViewBag.TotalBill = "0";
            ViewBag.TotalQty = "0";
            ViewBag.TotalAmount = "0.00";
            ViewBag.TotalBillTax = "0";

            ViewBag.FairList = fairs;
            ViewBag.StartDate = startDate?.ToString("dd/MM/yyyy");
            ViewBag.EndDate = endDate?.ToString("dd/MM/yyyy");
            ViewBag.SelectedFairDesc = fairDesc;

            return View("Index", new UploadFairData { selectFairItems = fairs });
        }

        public async Task<IActionResult> SelectFairData(int fairId, string startDate = null, string endDate = null, string fairDesc = "")
        {
            var empId = HttpContext.Session.GetString("EMP_ID");

            if (string.IsNullOrEmpty(empId))
            {

                return RedirectToAction("Index", "Login");
            }
            try
            {
                var (fairData, selectFairItems, totalBill, totalQty, totalAmount, totalBillTax)= await _approvedServices.GetFairDataAsync(fairId, startDate, endDate, fairDesc);


                var model = new UploadFairData
                {
                    FairData = fairData,
                    selectFairItems = selectFairItems,
                    SelectFairId = fairId
                };


                ViewBag.TotalBill = totalBill.ToString("N0");
                ViewBag.TotalQty = totalQty.ToString("N0");
                ViewBag.TotalAmount = totalAmount.ToString("N2");
                ViewBag.TotalBillTax = totalBillTax.ToString("N0");

                ViewBag.StartDate = startDate;
                ViewBag.EndDate = endDate;
                ViewBag.SelectedFairDesc = fairDesc;

                return View("Index", model);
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

        public async Task<IActionResult> GetFileDetail(int fileId, string fileType)
        {
            var model = await _approvedServices.GetFileDetailAsync(fileId, fileType);

            if (model == null)
                return NotFound("File not found.");

            return PartialView("FileDetailTable", model);
        }


        [HttpPost]
        public async Task<IActionResult> Save(string SaveForm, string selectedBookIds, string ApprovedNote, string incorrectBookIds)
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
                bool success = await _approvedServices.ApproveBooksAsync(selectedBookIds,ApprovedNote,incorrectBookIds,empId,url,ip);
                TempData["SaveSuccess"] = success ? "Approved Success!" : null;
                TempData["ErrorMessage"] = success ? null : "เกิดข้อผิดพลาดระหว่างบันทึกข้อมูล!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error approving books");
                TempData["ErrorMessage"] = "เกิดข้อผิดพลาดระหว่างบันทึกข้อมูล!";
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> RejectData(string selectedBookIds, string rejectNote)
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
                bool success = await _approvedServices.RejectBooksAsync(selectedBookIds, rejectNote, empId, url, ip);
                TempData["SaveSuccess"] = success ? "Rejected Success!" : null;
                TempData["ErrorMessage"] = success ? null : "เกิดข้อผิดพลาดระหว่างบันทึกข้อมูล!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error rejecting books");
                TempData["ErrorMessage"] = "เกิดข้อผิดพลาดระหว่างบันทึกข้อมูล!";
            }

            return RedirectToAction("Index");
        }  
    }
}
