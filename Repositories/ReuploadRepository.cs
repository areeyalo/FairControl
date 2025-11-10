using FairControlManagement.Data;
using FairControlManagement.Exceptions;
using FairControlManagement.Interfaces;
using FairControlManagement.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace FairControlManagement.Repositories
{
    public class ReuploadRepository : IReuploadRepository
    {
        private readonly WacoalMonitoringDatabaseContext _monitoringContext;
        private readonly fairdatabaseContext _fairContext;

        public ReuploadRepository(WacoalMonitoringDatabaseContext monitoringContext, fairdatabaseContext fairContext)
        {
            _monitoringContext = monitoringContext;
            _fairContext = fairContext;
        }

        public async Task<List<FairData>> GetFariNameListByDate(DateTime startDate)
        {
            try
            {
                return await _fairContext.FairData.Where(t => t.FAIR_START_DATE >= startDate).OrderByDescending(f => f.FAIR_ID).ToListAsync();
            }
            catch (Exception ex)
            {
                throw new RepositoryException($"Failed To Get Fair Data: {ex.Message}", ex);

            }
        }

        public async Task<List<TempReserveBook>> GetTempReserveBooksByFairId(int fairId)
        {
            try
            {
                return await _monitoringContext.tempReserveBooks.Where(t => t.FAIR_ID == fairId).OrderBy(t => t.RESERVE_BOOK).ToListAsync();
            }
            catch(Exception ex)
            {
                throw new RepositoryException($"Failed To Search Reserved Book: {ex.Message}", ex);

            }
        }
    }
}
