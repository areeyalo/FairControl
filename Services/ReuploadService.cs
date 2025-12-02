using System.Net;
using System.Text;
using System.Text.Json;
using faircontrolmanagement.DTO;
using faircontrolmanagement.Models;
using FairControlManagement.Data;
using FairControlManagement.Exceptions;
using FairControlManagement.Interfaces;
using FairControlManagement.Models;
using FluentFTP;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.CodeAnalysis.Options;
using Microsoft.Extensions.Options;

namespace FairControlManagement.Services
{
    public class ReuploadService : IReuploadService
    {
        private readonly IReuploadRepository _reuploadRepository;
        private readonly IFtpService _ftpService;

        private readonly WebAPISetting _webAPISetting;

        public ReuploadService(IReuploadRepository reuploadRepository, IFtpService ftpService, IOptions<WebAPISetting> options)
        {
            _reuploadRepository = reuploadRepository;
            _ftpService = ftpService;
            _webAPISetting = options.Value;
        }

        public async Task<List<SelectListItem>> GetListReserveBookByFairId(int fairId)
        {
            var reserveBookList = await _reuploadRepository.GetBookIdListByFairId(fairId);

            return reserveBookList.Select(f => new SelectListItem
            {
                Value = f.BOOK_ID.ToString(),
                Text = $"Book: {f.BOOK_ID} (วันที่: {f.ACTIVEDATE:dd/MM/yyyy}) (ประเภท: {f.COM_TYPE_CODE})"
            }).ToList();

        }

        public async Task<List<SelectListItem>> GetFairNamebyLastNYear(int lastnYear, string fairStatus)
        {
            DateTime startDate = DateTime.Now.AddYears(lastnYear);
            var fairs = await _reuploadRepository.GetFariNameListByDate(startDate, fairStatus);

            return fairs.Select(f => new SelectListItem
            {
                Value = f.FAIR_ID.ToString(),
                Text = $"{f.FAIR_ID} - {f.FAIR_DESC} - ({f.FAIR_START_DATE:dd/MM/yyyy} - {f.FAIR_END_DATE:dd/MM/yyyy})"
            }).ToList();
        }

        public async Task<string> ReuploadReportData(int fairId, List<string> bookIdList, string empId)
        {
            string result = string.Empty;
            try
            {
                if (bookIdList.Count > 0)
                {
                    foreach (string bookId in bookIdList)
                    {
                        //find year by bookId & fairId
                        List<TempReserveBook> reserveBook = await _reuploadRepository.GetTempReserveBookByBookIdAndFairId(fairId, bookId);
                        if (reserveBook.Count > 0)
                        {
                            string? active_date = reserveBook[0].ACTIVATEDATE == null ? "" : reserveBook[0].ACTIVATEDATE.ToString();
                            if (!string.IsNullOrEmpty(active_date))
                            {
                                string year = DateTime.Parse(active_date).Year.ToString();
                                string ftpPath = $"/ftpbill/bills_pdf/{year}/Book_{bookId}/reports";
                                //get ftp files name list
                                List<string> fileNames = await _ftpService.GetFtpFiles(ftpPath);
                                if (fileNames.Count > 0)
                                {
                                    var fileName_Report_book = fileNames.FirstOrDefault(x => x.Contains("report_book_"));
                                    var fileName_Report_product = fileNames.FirstOrDefault(x => x.Contains("report_product_"));
                                    Console.WriteLine($"Reupload file Report Book: {fileName_Report_book} for BookId: {bookId}");
                                    Console.WriteLine($"Reupload file Report Product: {fileName_Report_product} for BookId: {bookId}");


                                    //re-upload report book data
                                    if (!string.IsNullOrEmpty(fileName_Report_book))
                                    {
                                        //flag delete old report book file
                                        List<ReportBookHeader> reports = await _reuploadRepository.GetReportBookHeaderByBookIdAndFairId(fairId, bookId);
                                        if (reports.Count > 0)
                                        {
                                            //found old report book data, start flag delete
                                            foreach (ReportBookHeader report in reports)
                                            {
                                                await _reuploadRepository.FlagDeleteOldReportBookFile(report, empId);
                                            }
                                        }

                                        //start re-upload report book via python api
                                        result = await GetReportBookDatafromPDF(fileName_Report_book, empId);
                                    }

                                    //re-upload report product data
                                    if (!string.IsNullOrEmpty(fileName_Report_product))
                                    {
                                        List<ReportProductHeader> reportProducts = await _reuploadRepository.GetReportProductHeaderByBookIdAndFairId(fairId, bookId);
                                        if (reportProducts.Count > 0)
                                        {
                                            //found old report product data, start flag delete
                                            foreach (ReportProductHeader reportProduct in reportProducts)
                                            {
                                                await _reuploadRepository.FlagDeleteOldReportProductFile(reportProduct, empId);
                                            }
                                        }
                                        //start re-upload report product via python api
                                        result = await GetReportProductDatafromPDF(fileName_Report_product, empId);
                                    }

                                }
                            }

                        }
                    }
                }

                return result;
            }
            catch (Exception ex)
            {
                return $"❌ {ex.Message}";
            }

        }

        public async Task<List<string>> GetDataListReserveBookByFairId(int fairId)
        {
            var reserveBookList = await _reuploadRepository.GetBookIdListByFairId(fairId);
            return reserveBookList.Select(f => f.BOOK_ID?.ToString() ?? "").ToList();
        }

        public async Task<string> GetReportBookDatafromPDF(string ftpPath, string empId)
        {
            try
            {
                ReportBookBodyDTO reportBook = new ReportBookBodyDTO()
                {
                    FilePath = ftpPath,
                    CreatedBy = empId
                };
                string jsonData = JsonSerializer.Serialize(reportBook);

                using var client = new HttpClient();

                var content = new StringContent(jsonData, Encoding.UTF8, "application/json");
                string url = _webAPISetting.Host + "/upload/report_book";
                HttpResponseMessage response = await client.PostAsync(url, content);

                string result = await response.Content.ReadAsStringAsync();
                return result;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetReportBookDatafromPDF: {ex.Message}");
                throw new RepositoryException($"Failed from GetReportBookDatafromPDF: {ex.Message}", ex);
            }

        }

        public async Task<string> GetReportProductDatafromPDF(string ftpPath, string empId)
        {
            try
            {
                ReportBookBodyDTO reportBook = new ReportBookBodyDTO()
                {
                    FilePath = ftpPath,
                    CreatedBy = empId
                };
                string jsonData = JsonSerializer.Serialize(reportBook);

                using var client = new HttpClient();

                var content = new StringContent(jsonData, Encoding.UTF8, "application/json");
                string url = _webAPISetting.Host + "/upload/report_product";
                HttpResponseMessage response = await client.PostAsync(url, content);

                string result = await response.Content.ReadAsStringAsync();
                return result;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetReportBookDatafromPDF: {ex.Message}");
                throw new RepositoryException($"Failed from GetReportBookDatafromPDF: {ex.Message}", ex);
            }

        }

        public async Task<List<ReportBookHeader>> GetReportBookDatabyFairId(int fairId)
        {
            try
            {
                return await _reuploadRepository.GetReportBookHeaderByFairId(fairId);
            }
            catch (Exception ex)
            {
                throw new RepositoryException($"Failed from Get Report Book Data by Fair Id: {ex.Message}", ex);
            }
        }

        public async Task<List<ReportProductHeader>> GetReportProductDatabyFairId(int fairId)
        {
            try
            {
                return await _reuploadRepository.GetReportProductHeaderByFairId(fairId);
            }
            catch (Exception ex)
            {
                throw new RepositoryException($"Failed from Get Report Product Data by Fair Id: {ex.Message}", ex);
            }
        }

        public async Task<List<ReportBookDetail>> GetReportBookDetailByReportId(int reportId)
        {
            try
            {
                return await _reuploadRepository.GetReportBookDetailByReportId(reportId);

            }
            catch (Exception ex)
            {
                throw new RepositoryException($"Failed from Get Report Book Data by report Id {ex.Message}", ex);
            }
        }

        public async Task<List<ReportProductDetail>> GetReportProductDetailByDataId(int dataId)
        {
            try
            {
                return await _reuploadRepository.GetReportProductDetailByDataId(dataId);

            }
            catch (Exception ex)
            {
                throw new RepositoryException($"Failed from Get Report product Data by data id: {ex.Message}", ex);
            }
        }

        public async Task<List<ReportBookHeader>> GetReportBookHeaderByReportId(int reportId)
        {
            try
            {
                return await _reuploadRepository.GetReportBookHeaderByReportId(reportId);

            }
            catch (Exception ex)
            {
                throw new RepositoryException($"Failed from Get Report book header by report id: {ex.Message}", ex);
            }
        }

        public async Task<List<ReportBookCashier>> GetReportBookCashierbyReportId(int reportId)
        {
            try
            {
                return await _reuploadRepository.GetReportBookCashierByReportId(reportId);
            }
            catch (Exception ex)
            {
                throw new RepositoryException($"Failed from Get Report book cashier by report id: {ex.Message}", ex);
            }
        }
    }
}
