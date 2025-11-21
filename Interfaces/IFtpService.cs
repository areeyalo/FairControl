namespace FairControlManagement.Interfaces
{
    public interface IFtpService
    {
       Task<List<string>> GetFtpFiles(string ftpPath);

       Task<Stream> DownloadFileFromFTP(string ftpPath);
    }
}
