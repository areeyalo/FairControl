using FairControlManagement.DTO;
using FairControlManagement.Models;
using HtmlAgilityPack;
using Microsoft.Data.SqlClient;

namespace FairControlManagement.Interfaces
{
    public interface IDownloadRepository
    {
        List<FairStatementDownload> GetFairData(DateTime startDate, DateTime endDate);
        List<FairStatementDownload> GetFairData(DateTime? startDate, DateTime? endDate);

        //Task<List<(int FairId, string BookNo)>> ParseSelectedFairId(string[] selectedFairId);

        //Task<List<SaleConsign>> GetSaleConsignAsync(List<int> fairIds);

        List<Logs> GetDownloadLogs();
        Dictionary<string, (string Name, string Surname)> GetUsersLookup();


        //Task InsertBapiHeaderAsync(SqlConnection conn, SqlTransaction transaction,
        //                           BapiOrderHeader bapiHeader, string empId);

        //Task InsertBapiItemAsync(SqlConnection conn, SqlTransaction transaction,
        //                         BapiOrderItem bapiItem);
        HtmlDocument LoadHtmlTable(string html);
    }
}
