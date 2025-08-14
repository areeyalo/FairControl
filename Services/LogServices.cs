using System.Data;
using FairControlManagement.DTO;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;



namespace FairControlManagement.Services
{
    public class LogServices
    {
        private readonly string _connectionString;


        public LogServices(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }
        public async Task SaveLog(string action, string detail, string status, string createdBy, string url, string ip)
        {
            using (var conn = new SqlConnection(_connectionString))
            {
                try
                {
                    string query = @"
                    INSERT INTO FCM_LOGS (LOG_ACTION, LOG_DETAIL, LOG_STATUS, CREATED_ON, CREATED_BY, LOG_URL, LOG_IP)
                    VALUES (@action, @detail, @status, GETDATE(), @createdBy, @url, @ip)";

                    await conn.OpenAsync();
                    using (var command = new SqlCommand(query, conn))
                    {
                        command.Parameters.AddWithValue("@action", action);
                        command.Parameters.AddWithValue("@detail", detail);
                        command.Parameters.AddWithValue("@status", status);
                        command.Parameters.AddWithValue("@createdBy", createdBy);
                        command.Parameters.AddWithValue("@url", url);
                        command.Parameters.AddWithValue("@ip", ip);

                        await command.ExecuteNonQueryAsync();
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"⚠️ Error saving log: {ex.Message}");
                }
            }
        }
    }
}