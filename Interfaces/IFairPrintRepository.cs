using FairControlManagement.DTO;
using FairControlManagement.Models;
using Microsoft.Data.SqlClient;

namespace FairControlManagement.Interfaces
{
    public interface IFairPrintRepository
    {
        Task<List<SaleConsign>> GetSaleConsignByFairIdsAsync(List<int> fairIds);

        Task InsertHeadersAsync(IEnumerable<SalesConsignPrintHeader> headers, string empId, SqlConnection conn, SqlTransaction tran);
        Task InsertItemsAsync(IEnumerable<SalesConsignPrintItems> items, SqlConnection conn, SqlTransaction tran);

        Task<List<Allocation>> GetAllocationAsync(List<string> selectedBooks, List<int> fairsIds);

        Task<List<OrderDetailDTO>> GetOrderDetailsAsync(List<string> selectedBooks, List<int> fairsIds);

        Task DeleteFairPrintDataByFairIdsAsync(List<int> fairsIds, SqlConnection conn, SqlTransaction tran);

        Task<List<string>> GetDistinctCustIdsByFairIdsAsync(List<int> fairIds);

        Task<List<FairDataDTO>> GetOrderTaxByBooksAndFairsAsync(List<string> selectedBooks, List<int> fairsIds);

        Task<Dictionary<(int FairId, string BookNo), (decimal SumQty, decimal SumNetPriceIncvat)>> GetSumOrderByFairAndBookAsync(
            List<int> fairIds, List<string> bookNos, SqlConnection conn, SqlTransaction tran);

        Task<Dictionary<(int FairId, string BookNo), (decimal SumQty, decimal SumNetPriceIncvat)>> GetSumTaxByFairAndBookAsync(
            List<int> fairIds, List<string> bookNos, SqlConnection conn, SqlTransaction tran);

        Task<int> SaveDownloadTextAsync(List<dynamic> updatedOrderDetails, List<int> fairsIds, string empId,decimal totalQtyTempAll, decimal totalNetPriceExcvatTempAll, decimal totalNetPriceIncvatTempAll,
             decimal totalVatTempAll, SqlConnection conn, SqlTransaction tran);

    }
}
