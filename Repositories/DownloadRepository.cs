using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using FairControlManagement.Controllers;
using FairControlManagement.Data;
using FairControlManagement.DTO;
using FairControlManagement.Interfaces;
using FairControlManagement.Models;
using HtmlAgilityPack;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace FairControlManagement.Repositories
{
    public class DownloadRepository : IDownloadRepository
    {
        private readonly fairdatabaseContext _context;
        private readonly IMasterDataServices _masterDataServices;

        public DownloadRepository(fairdatabaseContext context, IMasterDataServices masterDataServices)
        {
            _context = context;
            _masterDataServices = masterDataServices;

        }
        public List<FairStatementDownload> GetFairData(DateTime startDate, DateTime endDate)
        {
            return _context.UploadsFile
                .Where(f => f.FLAG_DEL == "0" &&
                            f.BILL_DATE >= startDate &&
                            f.BILL_DATE <= endDate)
                .Select(f => new FairStatementDownload
                {
                    FAIR_STATEMENT_CODE = f.FAIR_STATEMENT_CODE,
                    BILL_DATE = f.BILL_DATE
                })
                .ToList();
        }

        public List<FairStatementDownload> GetFairData(DateTime? startDate, DateTime? endDate)
        {
            var query = _context.UploadsFile
                .Where(f => f.FLAG_DEL == "0")
                .Select(f => new FairStatementDownload
                {
                    FAIR_STATEMENT_CODE = f.FAIR_STATEMENT_CODE,
                    BILL_DATE = f.BILL_DATE
                });

            if (startDate.HasValue)
                query = query.Where(f => f.BILL_DATE >= startDate.Value);

            if (endDate.HasValue)
                query = query.Where(f => f.BILL_DATE <= endDate.Value);

            return query.ToList();
        }

        public List<Logs> GetDownloadLogs()
        {
            return _context.Logs
                .Where(l => l.LOG_ACTION == "DOWNLOAD"
                         && l.LOG_DETAIL.Contains("DOWNLOAD FAIR ID :"))
                .ToList();
        }

        public Dictionary<string, (string Name, string Surname)> GetUsersLookup()
        {
            return _context.UsersName
                .Select(u => new
                {
                    u.EMP_ID,
                    u.EMP_NAME,
                    u.EMP_SURNAME
                })
                .ToList() 
                .ToDictionary(
                    x => x.EMP_ID,
                    x => (x.EMP_NAME, x.EMP_SURNAME)
                );
        }


        //public async Task<List<(int FairId, string BookNo)>> ParseSelectedFairId(string[] selectedFairId)
        //{
        //    var selectedList = new List<(int FairId, string BookNo)>();

        //    foreach (var item in selectedFairId)
        //    {
        //        if (string.IsNullOrWhiteSpace(item)) continue;

        //        foreach (var segment in item.Split(',', StringSplitOptions.RemoveEmptyEntries))
        //        {
        //            var parts = segment.Split('|');
        //            if (parts.Length == 2 && int.TryParse(parts[0], out int fairId))
        //            {
        //                selectedList.Add((fairId, parts[1].Trim()));
        //            }
        //        }
        //    }
        //    return selectedList;
        //}

        //public async Task<List<SaleConsign>> GetSaleConsignAsync(List<int> fairIds)
        //{
        //    var saleConsigns = new List<SaleConsign>();

        //    using var conn = _context.Database.GetDbConnection();
        //    await conn.OpenAsync();
        //    using var cmd = conn.CreateCommand();

        //    var parameters = new List<string>();
        //    for (int i = 0; i < fairIds.Count; i++)
        //    {
        //        var pName = "@FairId" + i;

        //        var p = cmd.CreateParameter();
        //        p.ParameterName = pName;
        //        p.Value = fairIds[i];
        //        cmd.Parameters.Add(p);

        //        parameters.Add(pName);
        //    }

        //    cmd.CommandText = $@"
        //SELECT sc.SALES_CONSIGN_NO, convert(varchar, sc.CREATE_ON, 23) AS SALES_DATE, sc.SOLD_TO
        //FROM SHEET_SALES_HEADER sh
        //INNER JOIN SALES_CONSIGN_HEADER sc ON sh.HEAD_ID = sc.HEAD_ID
        //WHERE sh.FAIR_ID IN ({string.Join(",", parameters)})
        //GROUP BY sc.SALES_CONSIGN_NO, sc.CREATE_ON, sc.SOLD_TO";

        //    using var reader = await cmd.ExecuteReaderAsync();
        //    while (await reader.ReadAsync())
        //    {
        //        saleConsigns.Add(new SaleConsign
        //        {
        //            SALES_NO = reader["SALES_CONSIGN_NO"].ToString(),
        //            SALES_DATE = reader["SALES_DATE"].ToString(),
        //            SOLD_TO = reader["SOLD_TO"].ToString()
        //        });
        //    }

        //    return saleConsigns;
        //}

        //public async Task InsertBapiHeaderAsync(SqlConnection conn, SqlTransaction transaction,
        //                                        BapiOrderHeader bapiHeader, string empId)
        //{
        //    var sql = @"
        //INSERT INTO FCM_SALES_CONSIGN_PRINT_HEADER 
        //(SALES_NO, DELIVERY_NO, SALES_ORG, DISTR_CHAN, DIVISION, SOLD_TO, PO_NUMBER,
        // DOC_DATE, TOT_REQ_QTY, TOT_NET_VALUE, TOT_VAT_VALUE, MMTYPE, MOV_PR, CREATE_ON,
        // CREATE_BY, FAIR_ID, TOT_DLV_QTY, FAIR_NAME, TOT_ISSUE_QTY, TOT_BAL_QTY, TOT_PICKUP_QTY)
        //VALUES
        //(@SALES_NO, @DELIVERY_NO, @SALES_ORG, @DISTR_CHAN, @DIVISION, @SOLD_TO, @PO_NUMBER,
        // @DOC_DATE, @TOT_REQ_QTY, @TOT_NET_VALUE, @TOT_VAT_VALUE, @MMTYPE, @MOV_PR, @CREATE_ON,
        // @CREATE_BY, @FAIR_ID, @TOT_DLV_QTY, @FAIR_NAME, @TOT_ISSUE_QTY, @TOT_BAL_QTY, @TOT_PICKUP_QTY)";

        //    using var cmd = new SqlCommand(sql, conn, transaction);
        //    cmd.Parameters.AddWithValue("@SALES_NO", bapiHeader.SALES_NO ?? (object)DBNull.Value);
        //    cmd.Parameters.AddWithValue("@DELIVERY_NO", bapiHeader.DELIVERY_NO ?? (object)DBNull.Value);
        //    cmd.Parameters.AddWithValue("@SALES_ORG", bapiHeader.SALES_ORG ?? (object)DBNull.Value);
        //    cmd.Parameters.AddWithValue("@DISTR_CHAN", bapiHeader.DISTR_CHAN ?? (object)DBNull.Value);
        //    cmd.Parameters.AddWithValue("@DIVISION", bapiHeader.DIVISION ?? (object)DBNull.Value);
        //    cmd.Parameters.AddWithValue("@SOLD_TO", bapiHeader.SOLD_TO ?? (object)DBNull.Value);
        //    cmd.Parameters.AddWithValue("@PO_NUMBER", bapiHeader.PO_NUMBER ?? (object)DBNull.Value);
        //    cmd.Parameters.AddWithValue("@DOC_DATE", bapiHeader.DOC_DATE ?? (object)DBNull.Value);
        //    cmd.Parameters.AddWithValue("@TOT_REQ_QTY", (object?)bapiHeader.TOT_REQ_QTY ?? DBNull.Value);
        //    cmd.Parameters.AddWithValue("@TOT_NET_VALUE", (object?)bapiHeader.TOT_NET_VALUE ?? DBNull.Value);
        //    cmd.Parameters.AddWithValue("@TOT_VAT_VALUE", (object?)bapiHeader.TOT_VAT_VALUE ?? DBNull.Value);
        //    cmd.Parameters.AddWithValue("@MMTYPE", bapiHeader.MMTYPE ?? (object)DBNull.Value);
        //    cmd.Parameters.AddWithValue("@MOV_PR", (object?)bapiHeader.MOV_PR ?? DBNull.Value);
        //    cmd.Parameters.AddWithValue("@CREATE_ON", DateTime.Now);
        //    cmd.Parameters.AddWithValue("@CREATE_BY", empId);
        //    cmd.Parameters.AddWithValue("@FAIR_ID", bapiHeader.FAIR_ID ?? (object)DBNull.Value);
        //    cmd.Parameters.AddWithValue("@TOT_DLV_QTY", (object?)bapiHeader.TOT_DLV_QTY ?? DBNull.Value);
        //    cmd.Parameters.AddWithValue("@FAIR_NAME", bapiHeader.FAIR_NAME ?? (object)DBNull.Value);
        //    cmd.Parameters.AddWithValue("@TOT_ISSUE_QTY", (object?)bapiHeader.TOT_ISSUE_QTY ?? DBNull.Value);
        //    cmd.Parameters.AddWithValue("@TOT_BAL_QTY", (object?)bapiHeader.TOT_BAL_QTY ?? DBNull.Value);
        //    cmd.Parameters.AddWithValue("@TOT_PICKUP_QTY", (object?)bapiHeader.TOT_PICKUP_QTY ?? DBNull.Value);

        //    await cmd.ExecuteNonQueryAsync();
        //}

        //public async Task InsertBapiItemAsync(SqlConnection conn, SqlTransaction transaction,
        //                                      BapiOrderItem bapiItem)
        //{
        //    var sql = @"
        //INSERT INTO FCM_SALES_CONSIGN_PRINT_ITEM 
        //(SALES_NO, SALES_ITEM, DELIVERY_NO, MATERIAL, REQ_QTY, NET_PRICE,
        // NET_VALUE, VAT_VALUE, MMTYPE, MOV_PR, PLANT, SHIP_POINT, STGE_LOC, 
        // DLV_QTY, SALES_UNIT, BASE_UOM, PROFIT_CTR, ACCT_ASSGT,
        // CREATED_BY, BUILDING, FLOOR, RETAIL_PRICE, RETAIL_PRICE_INCVAT,
        // NETPRICE_INCVAT, MATERIAL_GROUP, STPRS, PICK_LOC, ISSUE_QTY, 
        // PICKUP_QTY, BAL_QTY, PRD_BUS, PRD_BUS_DESC)
        //VALUES
        //(@SALES_NO, @SALES_ITEM, @DELIVERY_NO, @MATERIAL, @REQ_QTY, @NET_PRICE,
        // @NET_VALUE, @VAT_VALUE, @MMTYPE, @MOV_PR, @PLANT, @SHIP_POINT,
        // @STGE_LOC, @DLV_QTY, @SALES_UNIT, @BASE_UOM, @PROFIT_CTR, @ACCT_ASSGT,
        // @CREATED_BY, @BUILDING, @FLOOR, @RETAIL_PRICE, @RETAIL_PRICE_INCVAT,
        // @NETPRICE_INCVAT, @MATERIAL_GROUP, @STPRS, @PICK_LOC, @ISSUE_QTY,
        // @PICKUP_QTY, @BAL_QTY, @PRD_BUS, @PRD_BUS_DESC)";

        //    using var cmd = new SqlCommand(sql, conn, transaction);

        //    cmd.Parameters.AddWithValue("@SALES_NO", bapiItem.SALES_NO ?? (object)DBNull.Value);
        //    cmd.Parameters.AddWithValue("@SALES_ITEM", bapiItem.SALES_ITEM ?? (object)DBNull.Value);
        //    cmd.Parameters.AddWithValue("@DELIVERY_NO", bapiItem.DELIVERY_NO ?? (object)DBNull.Value);
        //    cmd.Parameters.AddWithValue("@MATERIAL", bapiItem.MATERIAL ?? (object)DBNull.Value);
        //    cmd.Parameters.AddWithValue("@REQ_QTY", (object?)bapiItem.REQ_QTY ?? DBNull.Value);
        //    cmd.Parameters.AddWithValue("@NET_PRICE", (object?)bapiItem.NET_PRICE ?? DBNull.Value);
        //    cmd.Parameters.AddWithValue("@NET_VALUE", (object?)bapiItem.NET_VALUE ?? DBNull.Value);
        //    cmd.Parameters.AddWithValue("@VAT_VALUE", (object?)bapiItem.VAT_VALUE ?? DBNull.Value);

        //    cmd.Parameters.AddWithValue("@MMTYPE", bapiItem.MMTYPE ?? (object)DBNull.Value);
        //    cmd.Parameters.AddWithValue("@MOV_PR", (object?)bapiItem.MOV_PR ?? DBNull.Value);
        //    cmd.Parameters.AddWithValue("@PLANT", bapiItem.PLANT ?? (object)DBNull.Value);
        //    cmd.Parameters.AddWithValue("@SHIP_POINT", bapiItem.SHIP_POINT ?? (object)DBNull.Value);
        //    cmd.Parameters.AddWithValue("@STGE_LOC", bapiItem.STGE_LOC ?? (object)DBNull.Value);
        //    cmd.Parameters.AddWithValue("@DLV_QTY", (object?)bapiItem.DLV_QTY ?? DBNull.Value);

        //    cmd.Parameters.AddWithValue("@SALES_UNIT", bapiItem.SALES_UNIT ?? (object)DBNull.Value);
        //    cmd.Parameters.AddWithValue("@BASE_UOM", bapiItem.BASE_UOM ?? (object)DBNull.Value);
        //    cmd.Parameters.AddWithValue("@PROFIT_CTR", bapiItem.PROFIT_CTR ?? (object)DBNull.Value);
        //    cmd.Parameters.AddWithValue("@ACCT_ASSGT", bapiItem.ACCT_ASSGT ?? (object)DBNull.Value);

        //    cmd.Parameters.AddWithValue("@CREATED_BY", bapiItem.CREATED_BY ?? (object)DBNull.Value);
        //    cmd.Parameters.AddWithValue("@BUILDING", bapiItem.BUILDING ?? (object)DBNull.Value);
        //    cmd.Parameters.AddWithValue("@FLOOR", bapiItem.FLOOR ?? (object)DBNull.Value);

        //    cmd.Parameters.AddWithValue("@RETAIL_PRICE", (object?)bapiItem.RETAIL_PRICE ?? DBNull.Value);
        //    cmd.Parameters.AddWithValue("@RETAIL_PRICE_INCVAT", (object?)bapiItem.RETAIL_PRICE_INCVAT ?? DBNull.Value);
        //    cmd.Parameters.AddWithValue("@NETPRICE_INCVAT", (object?)bapiItem.NETPRICE_INCVAT ?? DBNull.Value);

        //    cmd.Parameters.AddWithValue("@MATERIAL_GROUP", bapiItem.MATKL ?? (object)DBNull.Value);
        //    cmd.Parameters.AddWithValue("@STPRS", (object?)bapiItem.STPRS ?? DBNull.Value);
        //    cmd.Parameters.AddWithValue("@PICK_LOC", bapiItem.PICK_LOC ?? (object)DBNull.Value);

        //    cmd.Parameters.AddWithValue("@ISSUE_QTY", (object?)bapiItem.ISSUE_QTY ?? DBNull.Value);
        //    cmd.Parameters.AddWithValue("@PICKUP_QTY", (object?)bapiItem.PICKUP_QTY ?? DBNull.Value);
        //    cmd.Parameters.AddWithValue("@BAL_QTY", (object?)bapiItem.BAL_QTY ?? DBNull.Value);

        //    cmd.Parameters.AddWithValue("@PRD_BUS", bapiItem.PRD_BUS ?? (object)DBNull.Value);
        //    cmd.Parameters.AddWithValue("@PRD_BUS_DESC", bapiItem.PRD_BUS_DESC ?? (object)DBNull.Value);

        //    await cmd.ExecuteNonQueryAsync();
        //}

        public HtmlDocument LoadHtmlTable(string html)
        {
            var doc = new HtmlAgilityPack.HtmlDocument();
            doc.LoadHtml(html);
            return doc;
        }
    }
}
