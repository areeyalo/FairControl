using Microsoft.Data.SqlClient;
using System.Data;

namespace FairControlManagement.Services
{
    public class RoleEntitiesServices
    {
        private readonly string _connectionString;

        public RoleEntitiesServices(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }

        public async Task<string> FindFirstPageLinkByRoleIdAsync(int roleId)
        {
            string firstPageLink = string.Empty;
            try
            {
                string queryStr = "SELECT TOP 1 PAGE_LINK FROM FCM_MASTER_PAGE WHERE ROLE_ID = @roleId ORDER BY PAGE_NO";

                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    using (SqlCommand command = new SqlCommand(queryStr, conn))
                    {
                        command.Parameters.Add("@roleId", SqlDbType.Int).Value = roleId;

                        await conn.OpenAsync();

                        using (SqlDataReader reader = await command.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())  
                            {
                                firstPageLink = reader["PAGE_LINK"].ToString().Trim();
                            }
                        }
                    }
                }
            }
            catch (Exception e)
            {
                throw new Exception("Error while fetching page link", e);
            }
            return firstPageLink;
        }

    }
}
