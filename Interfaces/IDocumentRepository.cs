using FairControlManagement.Models;

namespace FairControlManagement.Interfaces
{
    public interface IDocumentRepository
    {
        Task<dynamic> ExtractDataFromPDF(string pathFile);
        Task<string> UploadToFtpAsync(IFormFile file);

        Task<string> SavePDFToDatabase(string pathFile);

        Task<List<BookDataHeader>> GetBookDataHeaderList(string bookId, string dateStart, string dateEnd);

        Task<List<BookDataHeader>> GetBookDataHeaderByDataId(int dataId);
        Task<List<BookDataDetail>> GetBookDataDetailsByDataId(int dataId);
    }
}
