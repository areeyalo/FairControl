using faircontrolmanagement.DTO;
using FairControlManagement.Data;
using FairControlManagement.DTO;
using FairControlManagement.Interfaces;
using FairControlManagement.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileSystemGlobbing.Internal;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace FairControlManagement.Controllers
{
    public class ReuploadController : Controller
    {
        private readonly IReuploadService _reuploadService;
        private readonly IFtpService _ftpService;

        public ReuploadController(IReuploadService reuploadService, IFtpService ftpService)
        {
            _reuploadService = reuploadService;
            _ftpService = ftpService;
        }
        // GET: ReuploadController
        public async Task<IActionResult> Index()
        {
            try
            {
                var userProfile = HttpContext.Session.GetString("UserProfile");
                if (string.IsNullOrEmpty(userProfile))
                {
                    return RedirectToAction("Index", "Login");
                }
                var fairs = await _reuploadService.GetFairNamebyLastNYear(-3, "A") ?? new List<SelectListItem>();
                return View("Index", new ReuploadDTO() { FairNameList = fairs, FairNameListSearch = fairs });
            }
            catch (Exception ex)
            {
                return View("Index", new ReuploadDTO() { Message = $"Error from get fair name: {ex.Message}" });
            }

        }

        [HttpPost]
        public async Task<IActionResult> SearchFair(string fairId, List<string> bookId, string actionValue)
        {
            int fairId_i = 0;
            if (int.TryParse(fairId, out fairId_i)) fairId_i = int.Parse(fairId);

            try
            {
                //Search Fair
                if (actionValue.Equals("searchFair"))
                {
                    if (!string.IsNullOrEmpty(fairId))
                    {
                        //start find bookId list
                        var bookList = await _reuploadService.GetListReserveBookByFairId(fairId_i) ?? new List<SelectListItem>();
                        var fairList = await _reuploadService.GetFairNamebyLastNYear(-3, "A") ?? new List<SelectListItem>();
                        return View("Index", new ReuploadDTO() { ReserveBookList = bookList, FairNameList = fairList, FairNameListSearch = fairList, FairId = fairId_i, BookIdList = bookId });
                    }
                    else
                    {
                        return View("Index", new ReuploadDTO() { Message = "ไม่พบรหัส Fair Id" });
                    }
                }
                //Reupload PDF
                else if (actionValue.Equals("reupload"))
                {
                    if (bookId.Count > 0 && !string.IsNullOrEmpty(fairId))
                    {
                        //get user info
                        string? userProfile = HttpContext.Session.GetString("UserProfile");
                        var user = !string.IsNullOrEmpty(userProfile) ? JsonConvert.DeserializeObject<UserName>(userProfile) : null;
                        string empId = user?.EMP_ID ?? "";

                        #region start re-upload pdf
                        //Start Upload
                        string result = string.Empty;
                        if (bookId[0].Equals("All"))
                        {
                            //get all book id
                            List<string> bookIdList = await _reuploadService.GetDataListReserveBookByFairId(fairId_i);
                            result = await _reuploadService.ReuploadReportData(fairId_i, bookIdList, empId);
                        }
                        else
                        {
                            //send bookId directly
                            result = await _reuploadService.ReuploadReportData(fairId_i, bookId, empId);
                        }

                        //finalize data and return view
                        string returnMsg = result.Contains('❌') ? result : "✅ Re-Upload Successfully";
                        var fairs = await _reuploadService.GetFairNamebyLastNYear(-3, "A") ?? new List<SelectListItem>();
                        var bookList = string.IsNullOrEmpty(fairId) ? new List<SelectListItem>() : await _reuploadService.GetListReserveBookByFairId(int.Parse(fairId)) ?? new List<SelectListItem>();
                        return View("Index", new ReuploadDTO() { Message = returnMsg, FairNameList = fairs, FairNameListSearch = fairs, ReserveBookList = bookList, BookIdList = bookId, FairId = fairId_i });
                        #endregion
                    }
                    else
                    {
                        #region Data is not complete
                        var fairs = await _reuploadService.GetFairNamebyLastNYear(-3, "A") ?? new List<SelectListItem>();
                        var bookList = string.IsNullOrEmpty(fairId) ? new List<SelectListItem>() : await _reuploadService.GetListReserveBookByFairId(int.Parse(fairId)) ?? new List<SelectListItem>();

                        if (bookId.Count <= 0)
                        {
                            return View("Index", new ReuploadDTO() { Message = "⚠️ กรุณาเลือก Book Id ที่ต้องการ Re-Upload", FairNameList = fairs, FairNameListSearch = fairs, ReserveBookList = bookList, FairId = fairId_i, BookIdList = bookId });
                        }
                        else if (string.IsNullOrEmpty(fairId))
                        {
                            return View("Index", new ReuploadDTO() { Message = "⚠️ กรุณาเลือก Fair Id ที่ต้องการ Re-Upload", FairNameList = fairs, FairNameListSearch = fairs, ReserveBookList = bookList, FairId = fairId_i, BookIdList = bookId });
                        }
                        else
                        {
                            return View("Index", new ReuploadDTO() { Message = "⚠️ ไม่สามารถ Re-Upload ได้กรุณาตรวจสอบ", FairNameList = fairs, FairNameListSearch = fairs, ReserveBookList = bookList, FairId = fairId_i, BookIdList = bookId });
                        }
                        #endregion
                    }
                }
                else
                {
                    var fairs = await _reuploadService.GetFairNamebyLastNYear(-3, "A") ?? new List<SelectListItem>();
                    var bookList = string.IsNullOrEmpty(fairId) ? new List<SelectListItem>() : await _reuploadService.GetListReserveBookByFairId(int.Parse(fairId)) ?? new List<SelectListItem>();
                    return View("Index", new ReuploadDTO() { FairNameList = fairs, FairNameListSearch = fairs, ReserveBookList = bookList, BookIdList = bookId, FairId = fairId_i });
                }

            }
            catch (Exception ex)
            {
                var fairs = await _reuploadService.GetFairNamebyLastNYear(-3, "A") ?? new List<SelectListItem>();
                var bookList = string.IsNullOrEmpty(fairId) ? new List<SelectListItem>() : await _reuploadService.GetListReserveBookByFairId(int.Parse(fairId)) ?? new List<SelectListItem>();
                return View("Index", new ReuploadDTO() { Message = $"❌ {ex.Message}", FairNameList = fairs, FairNameListSearch = fairs, ReserveBookList = bookList, FairId = string.IsNullOrEmpty(fairId) ? 0 : fairId_i, BookIdList = bookId });
            }

        }

        [HttpPost]
        public async Task<IActionResult> SearchReportData(string fairId)
        {
            int fairId_i = 0;
            if (int.TryParse(fairId, out fairId_i)) fairId_i = int.Parse(fairId);

            try
            {
                var reportBook = await _reuploadService.GetReportBookDatabyFairId(fairId_i);
                var reportProduct = await _reuploadService.GetReportProductDatabyFairId(fairId_i);
                var fairs = await _reuploadService.GetFairNamebyLastNYear(-3, "A") ?? new List<SelectListItem>();
                return View("Index", new ReuploadDTO() { Message = "", FairNameList = fairs, FairNameListSearch = fairs, FairIdSearch = fairId_i, ReportBookHeader = reportBook, ReportProductHeader = reportProduct });
            }
            catch (Exception ex)
            {
                var fairs = await _reuploadService.GetFairNamebyLastNYear(-3, "A") ?? new List<SelectListItem>();
                return View("Index", new ReuploadDTO() { Message = $"❌ {ex.Message}", FairNameList = fairs, FairNameListSearch = fairs, FairIdSearch = string.IsNullOrEmpty(fairId) ? 0 : fairId_i });

            }
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ShowReportDetail(string reportId, string dataId)
        {
            int reportId_ = 0;
            if (int.TryParse(reportId, out reportId_)) reportId_ = int.Parse(reportId);

            int dataId_ = 0;
            if (int.TryParse(dataId, out dataId_)) dataId_ = int.Parse(dataId);
            try
            {
                var bookDetail = await _reuploadService.GetReportBookDetailByReportId(reportId_);
                var bookCashier = await _reuploadService.GetReportBookCashierbyReportId(reportId_);
                var productDetail = await _reuploadService.GetReportProductDetailByDataId(dataId_);
                var response = new ResponseData()
                {
                    Status = "Success",
                    Message = "",
                    StatusCode = 200,
                    BookDetail = bookDetail,
                    ProductDetail = productDetail,
                    CashierDetail = bookCashier
                };
                return Json(response);


            }
            catch (Exception ex)
            {
                var response = new ResponseData()
                {
                    Status = "Error",
                    Message = "Error from get report detail: " + ex.Message,
                    StatusCode = 501,
                    BookDetail = null,
                    ProductDetail = null,
                    CashierDetail = null
                };
                return Json(response);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DownloadFromFTP(string filePathBook, string filePathProduct, string bookId)
        {
            try
            {
                List<string> listFilePath = new List<string>()
                {
                    filePathBook,
                    filePathProduct
                };
                byte[] zipBytes = await _ftpService.DownloadZipFilesFromFTP(listFilePath);
                // Return ZIP file as a downloadable file
                return File(zipBytes, "application/zip", $"Report_PDF_Book_{bookId}.zip");
            }
            catch (Exception ex)
            {
                // จัดการข้อผิดพลาด
                return Content("Error downloading file: " + ex.Message);
            }
        }
    }
}
