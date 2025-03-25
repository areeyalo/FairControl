using System.Text.RegularExpressions;
using FairControlManagement.DTO;
using FairControlManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileSystemGlobbing.Internal;

namespace FairControlManagement.Controllers
{
    public class ApprovedController : Controller
    {
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<ApprovedController> _logger;
        private readonly fairdatabaseContext _context;

        public ApprovedController(ILogger<ApprovedController> logger, fairdatabaseContext context, IWebHostEnvironment env)
        {
            _env = env;
            _logger = logger;
            _context = context;
        }
       
        public IActionResult Approved(int? fairId)
        {
            try
            {
               
                var fairs = _context.UploadsFile
                    .Where(f => f.FLAG_DEL == "0" && f.FAIR_ID != null)
                    .Select(f => f.FAIR_ID.Value)
                    .Distinct()
                    .Join(
                        _context.FairData,
                        fairId => fairId,
                        fair => fair.FAIR_ID,
                        (fairId, fair) => new { fair.FAIR_ID, fair.FAIR_DESC }
                    )
                    .GroupBy(f => f.FAIR_ID)
                    .Select(g => new SelectListItem
                    {
                        Value = g.Key.ToString(),
                        Text = g.First().FAIR_DESC
                    })
                    .OrderBy(f => f.Text)
                    .ToList();

                if (!fairId.HasValue && fairs.Any())
                {
                    fairId = int.Parse(fairs.First().Value);
                }

                List<FairDataDTO> fairData = fairId.HasValue ? GetFairData(fairId.Value) : new List<FairDataDTO>();

                UploadFairData response = new UploadFairData
                {
                    selectFairItems = fairs,
                    FairData = fairData
                };

                ViewBag.SelectedFairId = fairId; 

               
                var groupedData = _context.UploadsFile
                    .Where(f => f.FLAG_DEL == "0" && (!fairId.HasValue || f.FAIR_ID == fairId))
                    .GroupBy(f => f.BOOK_NO)
                    .Select(g => new
                    {
                        TotalBill = g.FirstOrDefault().TOTAL_BILL ?? 0,
                        TotalQty = g.FirstOrDefault().TOTAL_QTY ?? 0,
                        TotalAmount = g.FirstOrDefault().TOTAL_AMOUNT ?? 0,
                        TotalBillTax = g.FirstOrDefault().TOTAL_BILLTAX ?? 0
                    }).ToList();

                ViewBag.TotalBill = groupedData.Sum(g => g.TotalBill).ToString("N0");
                ViewBag.TotalQty = groupedData.Sum(g => g.TotalQty).ToString("N0");
                ViewBag.TotalAmount = groupedData.Sum(g => g.TotalAmount).ToString("N0");
                ViewBag.TotalBillTax = groupedData.Sum(g => g.TotalBillTax).ToString("N0");

                return View(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching file status");
                return View();
            }
        }
        public IActionResult Search(DateTime? startDate = null, DateTime? endDate = null, string fairDesc = "")
        {
           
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
                .OrderBy(f => f.FAIR_ID)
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

           
            ViewBag.FairList = fairs;
            ViewBag.StartDate = startDate?.ToString("dd/MM/yyyy");
            ViewBag.EndDate = endDate?.ToString("dd/MM/yyyy");
            ViewBag.SelectedFairDesc = fairDesc;

            return View("Approved", response);
        }


        [HttpGet]
        public IActionResult GetFairSummary(int fairId)
        {
            try
            {
                var groupedData = _context.UploadsFile
                    .Where(f => f.FLAG_DEL == "0" && f.FAIR_ID == fairId)
                    .GroupBy(f => f.BOOK_NO)
                    .Select(g => new
                    {
                        TotalBill = g.FirstOrDefault().TOTAL_BILL ?? 0,
                        TotalQty = g.FirstOrDefault().TOTAL_QTY ?? 0,
                        TotalAmount = g.FirstOrDefault().TOTAL_AMOUNT ?? 0,
                        TotalBillTax = g.FirstOrDefault().TOTAL_BILLTAX ?? 0
                    }).ToList();

                var response = new
                {
                    TotalBill = groupedData.Sum(g => g.TotalBill).ToString("N0"),  
                    TotalQty = groupedData.Sum(g => g.TotalQty).ToString("N0"),   
                    TotalAmount = groupedData.Sum(g => g.TotalAmount).ToString("N0"), 
                    TotalBillTax = groupedData.Sum(g => g.TotalBillTax).ToString("N0") 
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching fair summary");
                return StatusCode(500, "Internal Server Error");
            }
        }




        public List<FairDataDTO> GetFairData(int fairId)
        {
            var uploadFiles = _context.UploadsFile
                .Where(f => f.FLAG_DEL == "0" && f.FAIR_ID == fairId)
                .ToList();
            var fairInfo = _context.FairData
               .Where(f => f.FAIR_ID == fairId)
               .Select(f => new { f.FAIR_ID, f.FAIR_DESC })
               .FirstOrDefault();

            var fairDataTable = uploadFiles
                .GroupBy(f => f.BOOK_NO)
                .SelectMany(group =>
                {
                    var bookId = group.Key;
                    var fileList = new List<FairDataDTO>();

                    var totalFile = group.FirstOrDefault(f => f.FILE_NAME.Contains("TOTAL") || f.FILE_NAME.Contains("STOT"));
                    var orderFile = group.FirstOrDefault(f => f.FILE_NAME.Contains("ORDER") || f.FILE_NAME.Contains("SORD"));
                    var taxFile = group.FirstOrDefault(f => f.FILE_NAME.Contains("TAX") || f.FILE_NAME.Contains("STAX"));


                    if (totalFile != null)
                    {
                        fileList.Add(new FairDataDTO
                        {
                            FILE_ID = totalFile.FILE_ID,
                            FAIR_ID = totalFile.FAIR_ID ?? 0,
                            FILE_NAME = totalFile.FILE_NAME ?? "-",
                            FAIR_STATEMENT_CODE = string.IsNullOrEmpty(totalFile.FAIR_STATEMENT_CODE) ? "-" : totalFile.FAIR_STATEMENT_CODE,
                            BOOK_ID = bookId,
                            TOTAL_BILL = totalFile.TOTAL_BILL ?? 0,
                            TOTAL_QTY = totalFile.TOTAL_QTY ?? 0,
                            TOTAL_AMOUNT = totalFile.TOTAL_AMOUNT ?? 0,
                            BILL_TAX_ID = (totalFile.TOTAL_BILLTAX ?? 0).ToString(),
                            TOTAL_NETAMT_INCVAT = totalFile.SUM_AMT_BILLTAX ?? 0,
                            FAIR_DESC = fairInfo != null ? fairInfo.FAIR_DESC : "-"
                        });
                    }

                    if (orderFile != null)
                    {
                        fileList.Add(new FairDataDTO
                        {
                            FILE_ID = orderFile.FILE_ID,
                            FAIR_ID = orderFile.FAIR_ID ?? 0,
                            FILE_NAME = orderFile.FILE_NAME ?? "-",
                            FAIR_STATEMENT_CODE = string.IsNullOrEmpty(orderFile.FAIR_STATEMENT_CODE) ? "-" : orderFile.FAIR_STATEMENT_CODE,
                            BOOK_ID = bookId,
                            TOTAL_BILL = orderFile.TOTAL_BILL ?? 0,
                            TOTAL_QTY = orderFile.TOTAL_QTY ?? 0,
                            TOTAL_AMOUNT = orderFile.TOTAL_AMOUNT ?? 0,
                            BILL_TAX_ID = "-",
                            TOTAL_NETAMT_INCVAT = 0,
                            FAIR_DESC = fairInfo != null ? fairInfo.FAIR_DESC : "-"
                        });
                    }

                    if (taxFile != null)
                    {
                        fileList.Add(new FairDataDTO
                        {
                            FILE_ID = taxFile.FILE_ID,
                            FAIR_ID = taxFile.FAIR_ID ?? 0,
                            FILE_NAME = taxFile.FILE_NAME ?? "-",
                            FAIR_STATEMENT_CODE = string.IsNullOrEmpty(taxFile.FAIR_STATEMENT_CODE) ? "-" : taxFile.FAIR_STATEMENT_CODE,
                            BOOK_ID = bookId,
                            TOTAL_BILL = 0,
                            TOTAL_QTY = 0,
                            TOTAL_AMOUNT = 0,
                            BILL_NO = "-",
                            BILL_TAX_ID = "-",
                            TOTAL_NETAMT_INCVAT = 0,
                            FAIR_DESC = fairInfo != null ? fairInfo.FAIR_DESC : "-"
                        });
                    }

                    return fileList;
                })
                .ToList();

            return fairDataTable;
        }

        public IActionResult GetFileDetail(int fileId, string fileType)
        {
            try
            {
                var file = _context.UploadsFile.FirstOrDefault(f => f.FILE_ID == fileId);

                if (file == null)
                {
                    return NotFound("File not found.");
                }

                var bookId = file.BOOK_NO;

                var fileIdsInSameBook = _context.UploadsFile
                    .Where(f => f.BOOK_NO == bookId)
                    .Select(f => f.FILE_ID)
                    .ToList();

                var model = new UploadFairData();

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

