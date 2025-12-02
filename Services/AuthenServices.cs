using System.Data;
using FairControlManagement.DTO;
using FairControlManagement.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;



namespace FairControlManagement.Services
{
    public class AuthenServices : IAuthenServices
    {
        private readonly IAuthenRepository _authenRepository;

        public AuthenServices(IAuthenRepository authenRepository)
        {
            _authenRepository = authenRepository;
        }

        public bool CheckValidUser(string empId, out string errorMsg)
        {
            errorMsg = "";
            string err = "";
            var user = _authenRepository.FindUsername(empId);

            if (user == null || user.FLAG_DEL == "1")
            {
                errorMsg = "คุณไม่มีสิทธิ์เข้าใช้งานในระบบ กรุณาขอเพิ่มสิทธิ์ผ่าน Memo Workflow (หากมีข้อสงสัยกรุณาติดต่อเบอร์ 423)";
                return false;
            }

            return true;
        }

        public async Task SaveLogsUserLoginAsync(string empId, string nameTh, string surnameTh)
        {
            await _authenRepository.SaveLogsUserLoginAsync(empId, nameTh, surnameTh);
        }

        public async Task<DataTable> GetUsernameRoleAsync(string empId)
        {
            return await _authenRepository.GetUsernameRoleAsync(empId);
        }

        public UserName FindUsername(string empId, ref string errorMsg)
        {
            return _authenRepository.FindUsername(empId);
        }
    }

}
