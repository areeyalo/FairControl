using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using FairControlManagement.Controllers;
using FairControlManagement.Data;
using FairControlManagement.DTO;
using FairControlManagement.Interfaces;
using FairControlManagement.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

public class AuthenRepository : IAuthenRepository
{
    private readonly string _connectionString;

    public AuthenRepository(IConfiguration config)
    {
        _connectionString = config.GetConnectionString("DefaultConnection");
    }

    public UserName FindUsername(string empId)
    {
        UserName userName = null;
        string queryStr = "SELECT * FROM MASTER_USERNAME WHERE EMP_ID = @empId";

        using (SqlConnection conn = new SqlConnection(_connectionString))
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
                            EMP_SURNAME = reader["EMP_SURNAME"].ToString()
                        };
                    }
                }
            }
        }

        return userName;
    }

    public async Task SaveLogsUserLoginAsync(string empId, string nameTh, string surnameTh)
    {
        using (SqlConnection conn = new SqlConnection(_connectionString))
        {
            string queryString = @"INSERT INTO FCM_LOG_USER_LOGIN
                                   (LOG_USERNAME, LOG_EMPNAME, LOG_EMPSURNAME, LOG_TIMESTAMP)
                                   VALUES(@empId, @empname, @empsurname, GETDATE())";

            await conn.OpenAsync();

            using (SqlCommand command = new SqlCommand(queryString, conn))
            {
                command.Parameters.Add("@empId", SqlDbType.NVarChar).Value = empId;
                command.Parameters.Add("@empname", SqlDbType.NVarChar).Value = nameTh;
                command.Parameters.Add("@empsurname", SqlDbType.NVarChar).Value = surnameTh;

                await command.ExecuteNonQueryAsync();
            }

            await SaveLogMasterUserAsync(empId, nameTh, surnameTh);
        }
    }

    public async Task SaveLogMasterUserAsync(string empId, string nameTh, string surnameTh)
    {
        string queryString = @"
            IF EXISTS(SELECT * FROM MASTER_USERNAME WHERE EMP_ID = @empId)
            BEGIN 
                UPDATE MASTER_USERNAME 
                SET EMP_NAME = @empname, EMP_SURNAME = @empsurname, LATEST_AUTHEN = GETDATE()
                WHERE EMP_ID = @empId
            END
            ELSE
            BEGIN
                INSERT INTO MASTER_USERNAME 
                (EMP_ID, EMP_NAME, EMP_SURNAME, FLAG_DEL, IS_LOCK, LATEST_AUTHEN)
                VALUES(@empId, @empname, @empsurname, '0', '1', GETDATE())
            END";

        using (SqlConnection conn = new SqlConnection(_connectionString))
        {
            await conn.OpenAsync();

            using (SqlCommand command = new SqlCommand(queryString, conn))
            {
                command.Parameters.Add("@empId", SqlDbType.NVarChar).Value = empId;
                command.Parameters.Add("@empname", SqlDbType.NVarChar).Value = nameTh;
                command.Parameters.Add("@empsurname", SqlDbType.NVarChar).Value = surnameTh;

                await command.ExecuteNonQueryAsync();
            }
        }
    }

    public async Task<DataTable> GetUsernameRoleAsync(string empId)
    {
        DataTable dt = new DataTable();

        string queryStr = @"
            SELECT mur.EMP_ID, mur.ROLE, mr.ROLE_ID
            FROM MASTER_USER_ROLE mur
            JOIN MASTER_ROLES mr ON mur.ROLE = mr.ROLE_NAME
            WHERE mur.EMP_ID = @empId AND mur.FLAG_DEL != '1'";

        using (SqlConnection conn = new SqlConnection(_connectionString))
        {
            await conn.OpenAsync();
            using (SqlCommand command = new SqlCommand(queryStr, conn))
            {
                command.Parameters.Add("@empId", SqlDbType.NVarChar).Value = empId;
                using (SqlDataAdapter adapter = new SqlDataAdapter(command))
                {
                    adapter.Fill(dt);
                }
            }
        }

        return dt;
    }
}
