using System.Data;
using FairControlManagement.DTO;

namespace FairControlManagement.Interfaces
{
    public interface IAuthenServices
    {
        bool CheckValidUser(string empId, out string errorMsg);

        Task SaveLogsUserLoginAsync(string empId, string nameTh, string surnameTh);

        Task<DataTable> GetUsernameRoleAsync(string empId);

        UserName FindUsername(string empId, ref string errMsg);
    }
}
