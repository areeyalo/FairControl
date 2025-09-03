using FairControlManagement.Models;

namespace FairControlManagement.Interfaces
{
    public interface IDocumentService
    {
        Task<string> UploadDocumentAsync(IFormFile file);

        Task<List<BookDataHeader>> GetBookDataHeader(string bookId, string dateStart, string dateEnd);

        Task<List<BookDataHeader>> GetBookDataHeaderByDataId(int dataId);
        Task<List<BookDataDetail>> GetBookDataDetailByDatalId(int dataId);
    }
}
