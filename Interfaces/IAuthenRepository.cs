using System.Data;
using FairControlManagement.DTO;

namespace FairControlManagement.Interfaces
{
    public interface IAuthenRepository
    {
        UserName FindUsername(string empId);
        Task SaveLogsUserLoginAsync(string empId, string nameTh, string surnameTh);
        Task SaveLogMasterUserAsync(string empId, string nameTh, string surnameTh);
        Task<DataTable> GetUsernameRoleAsync(string empId);
    }
}
