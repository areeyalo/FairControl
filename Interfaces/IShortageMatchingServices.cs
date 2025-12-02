using FairControlManagement.DTO;
using Microsoft.Data.SqlClient;

namespace FairControlManagement.Interfaces
{
    public interface IShortageMatchingServices
    {
        Task<ShortageCheckResult> MatchingAndShortageCheckAsync(List<string> selectedBooks,List<int> fairIds, string empId,SqlConnection conn,SqlTransaction tran);

    }
}
