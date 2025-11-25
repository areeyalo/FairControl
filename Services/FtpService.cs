using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FairControlManagement.Data;
using FairControlManagement.Interfaces;
using FluentFTP;
using System.Net;
using faircontrolmanagement.Data;
using Microsoft.Extensions.Options;
using FairControlManagement.Exceptions;
using System.IO.Compression;

namespace FairControlManagement.Services
{
    public class FtpService : IFtpService
    {

        private readonly FTPBillSetting _ftpSetting;

        public FtpService(IOptions<FTPBillSetting> options)
        {
            _ftpSetting = options.Value;
        }

        public async Task<Stream> DownloadFileFromFTP(string ftpPath)
        {
            try
            {
                // สร้าง FTP request
                FtpWebRequest ftpRequest = (FtpWebRequest)WebRequest.Create($"{_ftpSetting.Host}/{ftpPath}");
                ftpRequest.Method = WebRequestMethods.Ftp.DownloadFile;
                ftpRequest.Credentials = new NetworkCredential(_ftpSetting.Username, _ftpSetting.Password);

                // ดาวน์โหลดไฟล์จาก FTP
                FtpWebResponse ftpResponse = (FtpWebResponse)ftpRequest.GetResponse();
                Stream ftpStream = ftpResponse.GetResponseStream();

                // ส่งไฟล์ให้ผู้ใช้ดาวน์โหลด
                return ftpStream;
            }
            catch (Exception ex)
            {
                throw new RepositoryException($"Failed FTP: {ex.Message}", ex);
            }
        }

        public async Task<byte[]> DownloadZipFilesFromFTP(List<string> listFilePath)
        {
            try
            {
                using var zipStream = new MemoryStream();
                using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Create, leaveOpen: true))
                {
                    foreach (var remotePath in listFilePath)
                    {
                        var fileName = Path.GetFileName(remotePath);
                        var zipEntry = archive.CreateEntry(fileName, CompressionLevel.Optimal);
                        using var entryStream = zipEntry.Open();

                        var ftpUrl = $"{_ftpSetting.Host}/{remotePath}".Replace("\\", "/");

                        var request = (FtpWebRequest)WebRequest.Create(ftpUrl);
                        request.Method = WebRequestMethods.Ftp.DownloadFile;
                        request.Credentials = new NetworkCredential(_ftpSetting.Username, _ftpSetting.Password);
                        request.EnableSsl = false; // Set to true if your FTP uses SSL
                        request.UseBinary = true;
                        request.KeepAlive = false;

                        using var response = (FtpWebResponse)await request.GetResponseAsync();
                        using var responseStream = response.GetResponseStream();

                        if (responseStream != null)
                        {
                            await responseStream.CopyToAsync(entryStream);
                        }
                    }
                }

                // Prepare the ZIP for download
                zipStream.Position = 0;
                var zipBytes = zipStream.ToArray();
                return zipBytes;
            }
            catch (Exception ex)
            {
                throw new RepositoryException($"Failed FTP: {ex.Message}", ex);
            }
        }

        public async Task<List<string>> GetFtpFiles(string ftpPath)
        {
            try
            {
                var fileNames = new List<string>();
                using (var client = new FtpClient(_ftpSetting.Host))
                {
                    client.Credentials = new NetworkCredential(_ftpSetting.Username, _ftpSetting.Password);
                    client.Connect();
                    // Proceed with your FTP operations
                    var listing = client.GetListing(ftpPath).OrderByDescending(f => f.FullName).ToList();
                    foreach (var item in listing)
                    {
                        Console.WriteLine(item.FullName);
                        fileNames.Add(item.FullName);
                    }
                }

                return fileNames;
            }
            catch (Exception ex)
            {
                throw new RepositoryException($"Failed FTP: {ex.Message}", ex);
            }

        }
    }


}
