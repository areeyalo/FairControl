using FairControlManagement.Interfaces;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FairControlManagement.Services
{
    public class ReuploadService : IReuploadService
    {
        private readonly IReuploadRepository _reuploadRepository;

        public ReuploadService(IReuploadRepository reuploadRepository)
        {
            _reuploadRepository = reuploadRepository;
        }


        public async Task<List<SelectListItem>> GetListReserveBookByFairId(int fairId)
        {
            var reserveBookList = await _reuploadRepository.GetTempReserveBooksByFairId(fairId);

            return reserveBookList.Select(f => new SelectListItem
            {
                Value = f.RESERVE_BOOK.ToString().Trim(),
                Text = $"{f.RESERVE_BOOK.ToString().Trim()} ({f.ACTIVATEDATE:dd/MM/yyyy})"
            }).ToList();

        }

        public async Task<List<SelectListItem>> GetFairNamebyLastNYear(int lastnYear)
        {
            DateTime startDate = DateTime.Now.AddYears(lastnYear);
            var fairs = await _reuploadRepository.GetFariNameListByDate(startDate);

            return fairs.Select(f => new SelectListItem
            {
                Value = f.FAIR_ID.ToString(),
                Text = $"{f.FAIR_ID} - {f.FAIR_DESC} - ({f.FAIR_START_DATE:dd/MM/yyyy} - {f.FAIR_END_DATE:dd/MM/yyyy})"
            }).ToList();
        }

    }
}
