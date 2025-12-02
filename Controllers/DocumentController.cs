using FairControlManagement.DTO;
using FairControlManagement.Exceptions;
using FairControlManagement.Interfaces;
using FairControlManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace FairControlManagement.Controllers
{

    public class DocumentController : Controller
    {
        private readonly IDocumentService _documentService;

        public DocumentController(IDocumentService documentService)
        {
            _documentService = documentService;
        }

        // GET: DocumentController
        public ActionResult Index()
        {
            return View("Index", new DocumentDTO() { DateStart = DateTime.Now.AddDays(-7).ToString("yyyy-MM-dd"), DateEnd = DateTime.Now.ToString("yyyy-MM-dd") });
        }

        public async Task<IActionResult> GetData(int dataId)
        {
            try
            {
                List<BookDataHeader> header = await _documentService.GetBookDataHeaderByDataId(dataId);
                List<BookDataDetail> detail = await _documentService.GetBookDataDetailByDatalId(dataId);
                return PartialView("_ProductDetails", new DocumentDTO() { BookDataDetails = detail, BookDataHeaders = header });
            }
            catch (RepositoryException rex)
            {
                return PartialView("_ProductDetails", new DocumentDTO() { Message = rex.Message });
            }
            catch (Exception ex)
            {
                return PartialView("_ProductDetails", new DocumentDTO() { Message = "Unexpected error occurred: " + ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> UploadFile(IFormFile uploadFile)
        {
            if (uploadFile != null && uploadFile.Length > 0)
            {
                string result = await _documentService.UploadDocumentAsync(uploadFile);

                //ViewBag.Message = result;
                return View("Index", new DocumentDTO() { Message = result });
            }

            //ViewBag.Message = "No file selected.";
            return View("Index", new DocumentDTO() { Message = "No file selected" });
        }

        [HttpPost]
        public async Task<IActionResult> SearchDocument(IFormCollection collection)
        {
            string bookId = collection["bookId"].ToString().Trim();
            string dataDateStart = collection["dataDateStart"].ToString().Trim();
            string dataDateEnd = collection["dataDateEnd"].ToString().Trim();

            try
            {
                List<BookDataHeader> headers = await _documentService.GetBookDataHeader(bookId, dataDateStart, dataDateEnd);
                return View("Index", new DocumentDTO() { BookDataHeaders = headers, BookId = bookId, DateStart = dataDateStart, DateEnd = dataDateEnd });
            }
            catch (RepositoryException rex)
            {
                //pass the repository error to the view
                return View("Index", new DocumentDTO() { BookId = bookId, DateStart = dataDateStart, DateEnd = dataDateEnd, MessageSearch = rex.Message });
            }
            catch (Exception ex)
            {
                return View("Index", new DocumentDTO() { BookId = bookId, DateStart = dataDateStart, DateEnd = dataDateEnd, MessageSearch = "Unexpected error occurred: " + ex.Message });
            }

        }

        // POST: DocumentController/Create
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

        // GET: DocumentController/Edit/5
        public ActionResult Edit(int id)
        {
            return View();
        }

        // POST: DocumentController/Edit/5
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

        // GET: DocumentController/Delete/5
        public ActionResult Delete(int id)
        {
            return View();
        }

        // POST: DocumentController/Delete/5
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
