using faircontrolmanagement.Models;
using FairControlManagement.DTO;
using FairControlManagement.Models;

namespace FairControlManagement.Interfaces
{
    public interface IReuploadRepository
    {
        Task<List<FairBookDTO>> GetBookIdListByFairId(int fairId);

        Task<List<FairData>> GetFariNameListByDate(DateTime startDate, string fairStatus);

        Task<List<TempReserveBook>> GetTempReserveBookByBookIdAndFairId(int fairId, string bookId);
        void ReuploadPDFByBookId(int fairId, string bookIdStr);

        Task<int> FlagDeleteOldReportBookFile(ReportBookHeader model, string updatedBy);

        Task<List<ReportBookHeader>> GetReportBookHeaderByBookIdAndFairId(int fairId, string bookId);

        Task<List<ReportBookHeader>> GetReportBookHeaderByFairId(int fairId);

        Task<List<ReportProductHeader>> GetReportProductHeaderByBookIdAndFairId(int fairId, string bookId);

        Task<List<ReportProductHeader>> GetReportProductHeaderByFairId(int fariId);
        Task<int> FlagDeleteOldReportProductFile(ReportProductHeader model, string updatedBy);

        Task<List<ReportBookDetail>> GetReportBookDetailByReportId(int reportId);

        Task<List<ReportProductDetail>> GetReportProductDetailByDataId(int dataId);

        Task<List<ReportBookHeader>> GetReportBookHeaderByReportId(int reportId);

        Task<List<ReportBookCashier>> GetReportBookCashierByReportId(int reportId);

    }
}
