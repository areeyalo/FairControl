using AspNetCoreGeneratedDocument;
using FairControlManagement.Data;
using FairControlManagement.Exceptions;
using FairControlManagement.Interfaces;
using FairControlManagement.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using System;
using System.Globalization;
using System.Net;
using System.Security.Policy;
using System.Text;

namespace FairControlManagement.Repositories
{
    public class DocumentRepository : IDocumentRepository
    {
        private readonly FTPSetting _ftpSetting;
        private readonly WebAPISetting _webAPISetting;
        private readonly string _folderName = "uat/fcm";

        private readonly fairdatabaseContext _context;

        public DocumentRepository(fairdatabaseContext context, IOptions<FTPSetting> ftpSetting, IOptions<WebAPISetting> webapiSetting)
        {
            _context = context;
            _ftpSetting = ftpSetting.Value;
            _webAPISetting = webapiSetting.Value;
        }
        public async Task<string> SavePDFToDatabase(string pathFile)
        {
            try
            {
                string url = $"{_webAPISetting.Host}/upload";

                var data = new
                {
                    url = pathFile
                };
                string json = JsonConvert.SerializeObject(data); // convert object to JSON
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                using (HttpClient client = new HttpClient())
                {
                    HttpResponseMessage response = await client.PostAsync(url, content); // POST with JSON

                    if (response.IsSuccessStatusCode)
                    {
                        string result = await response.Content.ReadAsStringAsync();
                        return $"✅ Document uploaded successfully: {result}";
                    }
                    else
                    {
                        throw new RepositoryException((int)response.StatusCode + " Error calling API");
                    }
                }
            }
            catch (Exception ex)
            {
                throw new RepositoryException($"Failed to extract data from PDF file: {ex.Message}", ex);
            }
        }


        public async Task<List<BookDataDetail>> GetBookDataDetailsByDataId(int dataId)
        {
            try
            {
                return await _context.BookDataDetails.Where(p => p.DataId == dataId).ToListAsync();
            }
            catch (Exception ex)
            {
                throw new RepositoryException($"Failed to get Book data details: {ex.Message}", ex);
            }
        }
        public async Task<List<BookDataHeader>> GetBookDataHeaderByDataId(int dataId)
        {
            try
            {
                return await _context.BookDataHeaders.Where(p => p.DataId == dataId).ToListAsync();
            }
            catch (Exception ex)
            {
                throw new RepositoryException($"Failed to get Book data details: {ex.Message}", ex);
            }
        }

        public async Task<List<BookDataHeader>> GetBookDataHeaderList(string bookId, string dateStart, string dateEnd)
        {
            try
            {
                var query = _context.BookDataHeaders.AsQueryable();
                if (!string.IsNullOrEmpty(bookId))
                {
                    query = query.Where(p => !string.IsNullOrEmpty(p.BookId) && p.BookId.Contains(bookId));
                }

                //data date start
                if (!string.IsNullOrEmpty(dateStart))
                {
                    DateTime tmpDataDate;
                    if (DateTime.TryParseExact(dateStart, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out tmpDataDate))
                    {
                        query = query.Where(p => p.DataDate >= tmpDataDate);
                    }
                }

                //data date end
                if (!string.IsNullOrEmpty(dateEnd))
                {
                    DateTime tmpDataDate;
                    if (DateTime.TryParseExact(dateEnd, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out tmpDataDate))
                    {
                        query = query.Where(p => p.DataDate <= tmpDataDate);
                    }
                }
                return await query.ToListAsync();
            }
            catch (Exception ex)
            {
                //_logger.LogError(ex, "Error get Book data headers");
                throw new RepositoryException($"Failed to get Book data headers: {ex.Message}", ex);
            }

        }

        public async Task<string> UploadToFtpAsync(IFormFile file)
        {
            try
            {
                string unixTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
                string ftpFullPath = $"{_ftpSetting.Host}/{_folderName}/{unixTimestamp}_{file.FileName}";

                var request = (FtpWebRequest)WebRequest.Create(ftpFullPath);
                request.Method = WebRequestMethods.Ftp.UploadFile;

                request.Credentials = new NetworkCredential(_ftpSetting.Username, _ftpSetting.Password);
                request.UseBinary = true;
                request.UsePassive = true;
                request.KeepAlive = false;

                using (var ftpStream = request.GetRequestStream())
                {
                    await file.CopyToAsync(ftpStream);
                }

                using var response = (FtpWebResponse)request.GetResponse();
                return ftpFullPath;// $"✅ Document uploaded successfully: {response.StatusDescription}";
            }
            catch (Exception ex)
            {
                return $"Error upload document: {ex.Message}";
            }
        }

        public async Task<dynamic> ExtractDataFromPDF(string pathFile)
        {
            try
            {
                string url = $"{_webAPISetting.Host}/pdf/text";

                var data = new
                {
                    url = pathFile
                };
                string json = JsonConvert.SerializeObject(data); // convert object to JSON
                var content = new StringContent(json, Encoding.UTF8, "application/json");
                using (HttpClient client = new HttpClient())
                {
                    HttpResponseMessage response = await client.PostAsync(url, content); // POST with JSON

                    if (response.IsSuccessStatusCode)
                    {
                        string result = await response.Content.ReadAsStringAsync();
                        dynamic? obj = JsonConvert.DeserializeObject<dynamic>(result);
                        return obj;
                    }
                    else
                    {
                        throw new RepositoryException((int)response.StatusCode + " Error calling API");
                    }
                }
            }
            catch (Exception ex)
            {
                throw new RepositoryException($"Failed to extract data from PDF file: {ex.Message}", ex);
            }
        }
    }
}
