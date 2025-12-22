using System;
using System.Collections.Generic;
using System.Globalization;
using FairControlManagement.DTO;
using FairControlManagement.Models;
using FairControlManagement.Repositories;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FairControlManagement.Services
{
    public class TrackStatusServices : ITrackStatusServices
    {
        private readonly ITrackStatusRepository _trackStatusRepository;

        public TrackStatusServices(ITrackStatusRepository repository)
        {
            _trackStatusRepository = repository;
        }

        public List<FairDataDTO> GetFairData(DateTime startDate,DateTime endDate,out int totalSUM_QTY,out decimal totalSUM_NEW_VAT_AMT,
            out decimal totalSUM_NEW_NET_PRICE_EXCVAT,out decimal totalSUM_NETPRICE_INCVAT,out int totalNEW_TOTAL_BILL)
        {
            return _trackStatusRepository.GetFairData(
                startDate,
                endDate,
                out totalSUM_QTY,
                out totalSUM_NEW_VAT_AMT,
                out totalSUM_NEW_NET_PRICE_EXCVAT,
                out totalSUM_NETPRICE_INCVAT,
                out totalNEW_TOTAL_BILL
            );
        }


        public List<SelectListItem> GetFairs(DateTime? startDate = null, DateTime? endDate = null, string fairDesc = "") =>
            _trackStatusRepository.GetFairs(startDate, endDate, fairDesc);

        public List<SelectListItem> GetFairsByBillDate(DateTime? billStart = null, DateTime? billEnd = null, string fairDesc = "") =>
            _trackStatusRepository.GetFairsByBillDate(billStart, billEnd, fairDesc);


        public int GetTotalBookIndex(DateTime startDate, DateTime endDate) =>
            _trackStatusRepository.GetTotalBookIndex(startDate, endDate);

        public int GetTotalBookImportIndex(DateTime startDate, DateTime endDate) =>
            _trackStatusRepository.GetTotalBookImportIndex(startDate, endDate);

        public int GetTotalBookApprovedIndex(DateTime startDate, DateTime endDate) =>
            _trackStatusRepository.GetTotalBookApprovedIndex(startDate, endDate);
        public int CountTotalBook(List<(string BookNo, int StepId)> uploadBooks)
            => uploadBooks.Select(b => b.BookNo).Distinct().Count();

        public int CountTotalBookImport(List<(string BookNo, int StepId)> uploadBooks)
            => uploadBooks.Where(b => b.StepId == 10).Select(b => b.BookNo).Distinct().Count();

        public int CountTotalBookApproved(List<(string BookNo, int StepId)> uploadBooks)
            => uploadBooks.Where(b => b.StepId == 20).Select(b => b.BookNo).Distinct().Count();



        public UploadFairData SelectFairData(int? fairId, string startDate, string endDate,string billStart, string billEnd, string fairDesc,bool selectedBillDate, bool selectedFairDate, out int totalSUM_QTY, out decimal totalSUM_NEW_VAT_AMT,
          out decimal totalSUM_NEW_NET_PRICE_EXCVAT, out decimal totalSUM_NETPRICE_INCVAT, out int totalNEW_TOTAL_BILL)
        {
            return _trackStatusRepository.SelectFairData(
                fairId, startDate, endDate,
                billStart, billEnd, fairDesc,
                selectedBillDate, selectedFairDate,
                out totalSUM_QTY,
                out totalSUM_NEW_VAT_AMT,
                out totalSUM_NEW_NET_PRICE_EXCVAT,
                out totalSUM_NETPRICE_INCVAT,
                out totalNEW_TOTAL_BILL
            );
        }
   
        public UploadFairData FilterFairDataByStatus(UploadFairData data, int? status, int fairId)
        {
            if (data == null || data.FairData == null) return data;

            // Filter by status
            if (status.HasValue && status.Value > 0)
                data.FairData = data.FairData.Where(x => x.STEP_ID == status.Value).ToList();

            // Filter by fairId
            if (fairId > 0)
                data.FairData = data.FairData.Where(x => x.FAIR_ID == fairId).ToList();

            var filteredBooks = data.FairData
                .Select(x => new { BookNo = (x.BOOK_ID ?? "").Trim().ToLower(), StepId = x.STEP_ID ?? 0 })
                .ToList();

            data.TotalBook = filteredBooks.Select(b => b.BookNo).Distinct().Count();
            data.TotalBookImport = filteredBooks.Where(b => b.StepId == 10).Select(b => b.BookNo).Distinct().Count();
            data.TotalBookApproved = filteredBooks.Where(b => b.StepId == 20).Select(b => b.BookNo).Distinct().Count();
            data.TotalBookRejected = filteredBooks.Where(b => b.StepId == 30).Select(b => b.BookNo).Distinct().Count();

            return data;
        }

        public DateTime? ParseDate(string date)  
        {
            if (string.IsNullOrEmpty(date)) return null;
            if (DateTime.TryParseExact(date, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsed))
                return parsed;
            return null;
        }

        public UploadFairData GetFileDetail(int fileId, string fileType)
        {
            var model = new UploadFairData
            {
                CurrentFileType = fileType.ToUpper()
            };

            switch (fileType.ToUpper())
            {
                case "TOTAL":
                    model.ImportTotalFile = _trackStatusRepository.GetImportTotalFiles(fileId);
                    break;
                case "ORDER":
                    model.ImportOrderFile = _trackStatusRepository.GetImportOrderFiles(fileId);
                    break;
                case "TAX":
                    model.ImportTaxFile = _trackStatusRepository.GetImportTaxFiles(fileId);
                    break;
            }

            return model;
        }

    }

}
