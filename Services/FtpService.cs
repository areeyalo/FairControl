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

namespace FairControlManagement.Services
{
    public class FtpService : IFtpService
    {

        private readonly FTPBillSetting _ftpSetting;

        public FtpService(IOptions<FTPBillSetting> options)
        {
            _ftpSetting = options.Value;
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
