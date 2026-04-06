using DocumentFormat.OpenXml.InkML;
using faircontrolmanagement.Models;
using FairControlManagement.Data;
using FairControlManagement.DTO;
using FairControlManagement.Exceptions;
using FairControlManagement.Interfaces;
using FairControlManagement.Models;
using FluentFTP;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Configuration;
using System.Data;

namespace FairControlManagement.Repositories
{
    public class ReuploadRepository : IReuploadRepository
    {
        private readonly WacoalMonitoringDatabaseContext _monitoringContext;
        private readonly fairdatabaseContext _fairContext;

        private readonly IConfiguration Configuration;

        public ReuploadRepository(WacoalMonitoringDatabaseContext monitoringContext, fairdatabaseContext fairContext)
        {
            _monitoringContext = monitoringContext;
            _fairContext = fairContext;
        }

        public async Task<List<FairData>> GetFariNameListByDate(DateTime startDate, string fairStatus)
        {
            try
            {
                return await _fairContext.FairData.Where(t => t.FAIR_START_DATE >= startDate && t.FAIR_STATUS == fairStatus).OrderByDescending(f => f.FAIR_ID).ToListAsync();
            }
            catch (Exception ex)
            {
                throw new RepositoryException($"Failed To Get Fair Data: {ex.Message}", ex);

            }
        }

        public async Task<List<FairBookDTO>> GetBookIdListByFairId(int fairId)
        {
            try
            {
                var fairId_ = new SqlParameter("@fairId", fairId);

                return await _fairContext.FairBookDTO
                                   .FromSqlRaw(@"SELECT FAIR_ID, COM_ID, COM_STATUS, BOOK_ID , YEAR, COM_TYPE_CODE, ACTIVEDATE, CT.COM_TYPE_ID
                                                FROM FAIR_COM AS FC
                                                INNER JOIN FAIR_BOOK AS FB
                                                ON FC.FAIR_COM_ID = FB.FAIR_COM_ID

                                                INNER JOIN MASTER_COM_TYPE AS CT
                                                ON FC.COM_TYPE_ID = CT.COM_TYPE_ID
                                                WHERE FAIR_ID = @fairId
                                                AND ISNULL(COM_STATUS,'') = 'A'
                                                ORDER BY ACTIVEDATE, FC.COM_ID", fairId_).ToListAsync();
            }
            catch (Exception ex)
            {
                throw new RepositoryException($"Failed To Search Book: {ex.Message}", ex);

            }
        }

        public void ReuploadPDFByBookId(int fairId, string bookIdStr)
        {
            try
            {
                // string queryStr = "exec sp_process_reupload_pdf {"
                using (SqlConnection conn = new SqlConnection(Configuration.GetConnectionString("MyDb")))
                {
                    using (SqlCommand cmd = new SqlCommand("InsertLog", conn))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.AddWithValue("@UserId", 12);
                        cmd.Parameters.AddWithValue("@Message", "Login success");

                        conn.Open();
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                throw new RepositoryException($"Failed To Execute Store Procedure: {ex.Message}", ex);
            }

        }

        public async Task<List<TempReserveBook>> GetTempReserveBookByBookIdAndFairId(int fairId, string bookId)
        {
            try
            {
                return await _monitoringContext.tempReserveBooks.Where(t => t.FAIR_ID == fairId && t.RESERVE_BOOK == int.Parse(bookId)).ToListAsync();
            }
            catch (Exception ex)
            {
                throw new RepositoryException($"Failed To Get Temp Reserve Data: {ex.Message}", ex);

            }
        }

        public async Task<int> FlagDeleteOldReportBookFile(ReportBookHeader model, string updatedBy)
        {
            try
            {
                model.FLAG_DEL = true;
                model.UPDATED_ON = DateTime.Now;
                model.UPDATED_BY = updatedBy;
                return await _fairContext.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                throw new RepositoryException($"Failed To Flag Delete Old Report Book File: {ex.Message}", ex);
            }
        }

        public async Task<List<ReportBookHeader>> GetReportBookHeaderByBookIdAndFairId(int fairId, string bookId)
        {
           return await _fairContext.ReportBookHeader
                .Where(r => r.FAIR_ID == fairId && r.BOOK_ID == bookId && (r.FLAG_DEL == null || r.FLAG_DEL == false))
                .ToListAsync();
        }

        public async Task<List<ReportProductHeader>> GetReportProductHeaderByBookIdAndFairId(int fairId, string bookId)
        {
           return await  _fairContext.ReportProductHeader
                .Where(r => r.FAIR_ID == fairId && r.BOOK_ID == bookId && (r.FLAG_DEL == null || r.FLAG_DEL == false))
                .ToListAsync();
        }

        public async Task<int> FlagDeleteOldReportProductFile(ReportProductHeader model, string updatedBy)
        {
            try
            {
                model.FLAG_DEL = true;
                model.UPDATED_ON = DateTime.Now;
                model.UPDATED_BY = updatedBy;
                return await _fairContext.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                throw new RepositoryException($"Failed To Flag Delete Old Report Product File: {ex.Message}", ex);
            }
        }

        public async Task<List<ReportBookHeader>> GetReportBookHeaderByFairId(int fairId)
        {
            return await _fairContext.ReportBookHeader.Where(t => t.FAIR_ID == fairId && t.FLAG_DEL == false).ToListAsync();
        }

        public async Task<List<ReportProductHeader>> GetReportProductHeaderByFairId(int fariId)
        {
            return await _fairContext.ReportProductHeader.Where(t => t.FAIR_ID == fariId && (t.FLAG_DEL == false || t.FLAG_DEL == null)).ToListAsync();
        }

        public async Task<List<ReportBookDetail>> GetReportBookDetailByReportId(int reportId)
        {
           return await _fairContext.ReportBookDetails.Where(t => t.REPORT_ID == reportId).ToListAsync();
        }

        public async Task<List<ReportProductDetail>> GetReportProductDetailByDataId(int dataId)
        {
           return await _fairContext.ReportProductDetails.Where(t => t.DATA_ID == dataId).ToListAsync();
        }

        public async Task<List<ReportBookHeader>> GetReportBookHeaderByReportId(int reportId)
        {
            return await _fairContext.ReportBookHeader.Where(t => t.REPORT_ID == reportId).ToListAsync();
        }

        public async Task<List<ReportBookCashier>> GetReportBookCashierByReportId(int reportId)
        {
           return await _fairContext.ReportBookCashier.Where(t => t.REPORT_ID == reportId).ToListAsync();
        }
    }
}
