using System.Data;
using FairControlManagement.DTO;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;



namespace FairControlManagement.Services
{
    public class AuthenServices
    {
        private readonly string _connectionString;

        
        public AuthenServices(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }

        public async Task SaveLogsUserLoginAsync(string empId, string nameTh, string surnameTh)
        {
            string errMsg = string.Empty;

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    string queryString = @"INSERT INTO LOG_USER_LOGIN(LOG_USERNAME, LOG_EMPNAME, LOG_EMPSURNAME) 
                                           VALUES(@username, @empname, @empsurname)";
                    await conn.OpenAsync();

                    using (SqlCommand command = new SqlCommand(queryString, conn))
                    {
                        command.Parameters.Add("@username", SqlDbType.NVarChar).Value = empId;
                        command.Parameters.Add("@empname", SqlDbType.NVarChar).Value = nameTh;
                        command.Parameters.Add("@empsurname", SqlDbType.NVarChar).Value = surnameTh;

                        int result = await command.ExecuteNonQueryAsync();

                        if (result < 0)
                            errMsg = "Error occurred while saving user login log.";

                       
                        await SaveLogMasterUserAsync(empId, nameTh, surnameTh);
                    }
                }
                catch (Exception ex)
                {
                    errMsg = ex.Message;
                    
                }
            }
        }

      
        public async Task SaveLogMasterUserAsync(string empId, string nameTh, string surnameTh)
        {
            string errMsg = string.Empty;
            string queryString = $@"
                IF EXISTS(SELECT * FROM MASTER_USERNAME WHERE EMP_ID = @empId)
                BEGIN 
                    UPDATE MASTER_USERNAME 
                    SET EMP_NAME = @empname, EMP_SURNAME = @empsurname, LATEST_AUTHEN = GETDATE()
                    WHERE EMP_ID = @empId
                END
                ELSE
                BEGIN
                    INSERT INTO MASTER_USERNAME (EMP_ID, EMP_NAME, EMP_SURNAME, FLAG_DEL, IS_LOCK, LATEST_AUTHEN)
                    VALUES(@empId, @empname, @empsurname, '0', '1', GETDATE())
                END";

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    await conn.OpenAsync();
                    using (SqlCommand command = new SqlCommand(queryString, conn))
                    {
                        command.Parameters.Add("@empId", SqlDbType.NVarChar).Value = empId;
                        command.Parameters.Add("@empname", SqlDbType.NVarChar).Value = nameTh;
                        command.Parameters.Add("@empsurname", SqlDbType.NVarChar).Value = surnameTh;

                        int result = await command.ExecuteNonQueryAsync();

                        if (result < 0)
                            errMsg = "Error occurred while saving to master user table.";
                    }
                }
                catch (Exception ex)
                {
                    errMsg = ex.Message;
                  
                }
            }
        }


        public async Task<DataTable> GetUsernameRoleAsync(string empId)
        {
            DataTable dt = new DataTable();
            string errMsg = string.Empty;

            string queryStr = "SELECT * FROM MASTER_USER_ROLE WHERE EMP_ID = @empId AND FLAG_DEL != '1'";

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    await conn.OpenAsync();
                    using (SqlCommand command = new SqlCommand(queryStr, conn))
                    {
                      
                        if (string.IsNullOrEmpty(empId))
                        {
                            throw new ArgumentNullException("empId", "empId cannot be null or empty");
                        }

                        command.Parameters.Add("@empId", SqlDbType.NVarChar).Value = empId;

                        using (SqlDataAdapter adapter = new SqlDataAdapter(command))
                        {
                            adapter.Fill(dt);
                        }
                    }
                }
                catch (Exception ex)
                {
                    errMsg = ex.Message;
                   
                }
            }

            return dt;
        }

        public async Task<string> FindFirstPageLinkByRoleIdAsync(string roleId)
        {
            string pageLink = string.Empty;
            string query = "SELECT TOP 1 PAGE_NAME FROM FCM_MASTER_PAGE WHERE ROLE_ID = @roleId ORDER BY PAGE_ORDER ASC";

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                await conn.OpenAsync();
                using (SqlCommand command = new SqlCommand(query, conn))
                {
                    command.Parameters.Add("@roleId", SqlDbType.NVarChar).Value = roleId;
                    using (SqlDataReader reader = await command.ExecuteReaderAsync())
                    {
                        if (reader.Read())
                        {
                            pageLink = reader["PAGE_NAME"].ToString();
                        }
                    }
                }
            }

            return pageLink;
        }

        public UserName FindUsername(string empId, ref string errMsg)
        {
            UserName userName = null;
            string queryStr = "SELECT * FROM MASTER_USERNAME WHERE EMP_ID = @empId";

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                try
                {
                    conn.Open();
                    using (SqlCommand command = new SqlCommand(queryStr, conn))
                    {
                        command.Parameters.Add("@empId", SqlDbType.NVarChar).Value = empId;

                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                userName = new UserName
                                {
                                    EMP_ID = reader["EMP_ID"].ToString(),
                                    EMP_NAME = reader["EMP_NAME"].ToString(),
                                    EMP_SURNAME = reader["EMP_SURNAME"].ToString(),
                                 
                                };
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    errMsg = ex.Message;
                }
            }

            return userName;
        }
    }
}
