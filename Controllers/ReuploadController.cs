using FairControlManagement.Data;
using FairControlManagement.DTO;
using FairControlManagement.Interfaces;
using FairControlManagement.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileSystemGlobbing.Internal;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace FairControlManagement.Controllers
{
    public class ReuploadController : Controller
    {
        private readonly IReuploadService _reuploadService;

        public ReuploadController(IReuploadService reuploadService)
        {
            _reuploadService = reuploadService;
        }
        // GET: ReuploadController
        public async Task<IActionResult> Index()
        {
            try
            {
                var fairs = await _reuploadService.GetFairNamebyLastNYear(-3) ?? new List<SelectListItem>();
                return View("Index", new ReuploadDTO() { FairNameList = fairs });
            }
            catch (Exception ex)
            {
                return View("Index", new ReuploadDTO() { Message = $"Error from get fair name: {ex.Message}" });
            }

        }

        [HttpPost]
        public async Task<IActionResult> SearchFair(string fairId)
        {
            try
            {
                if (!string.IsNullOrEmpty(fairId))
                {
                    //start find bookId list
                    var bookList = await _reuploadService.GetListReserveBookByFairId(int.Parse(fairId)) ?? new List<SelectListItem>();
                    var fairList = await _reuploadService.GetFairNamebyLastNYear(-3) ?? new List<SelectListItem>();
                    return View("Index", new ReuploadDTO() { ReserveBookList = bookList, FairNameList = fairList, FairId = int.Parse(fairId) });
                }
                else
                {
                    return View("Index", new ReuploadDTO() { Message = "ไม่พบรหัส Fair Id" });
                }
            }
            catch (Exception ex)
            {
                return View("Index", new ReuploadDTO() { Message = ex.Message });
            }

        }
        // GET: ReuploadController/Details/5
        public ActionResult Details(int id)
        {
            return View();
        }

        // GET: ReuploadController/Create
        public ActionResult Create()
        {
            return View();
        }

        // POST: ReuploadController/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(IFormCollection collection)
        {
            try
            {
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                return View();
            }
        }

        // GET: ReuploadController/Edit/5
        public ActionResult Edit(int id)
        {
            return View();
        }

        // POST: ReuploadController/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(int id, IFormCollection collection)
        {
            try
            {
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                return View();
            }
        }

        // GET: ReuploadController/Delete/5
        public ActionResult Delete(int id)
        {
            return View();
        }

        // POST: ReuploadController/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id, IFormCollection collection)
        {
            try
            {
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                return View();
            }
        }

    }
}
