using FairControlManagement.Models;

namespace FairControlManagement.Interfaces
{
    public interface IReuploadRepository
    {
        Task<List<TempReserveBook>> GetTempReserveBooksByFairId(int fairId);

        Task<List<FairData>> GetFariNameListByDate(DateTime startDate);
    }
}
