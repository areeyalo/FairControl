using System;
using System.Data;
using FairControlManagement.Controllers;
using FairControlManagement.DTO;
using FairControlManagement.Interfaces;
using FairControlManagement.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FairControlManagement.Repositories
{
    public class FairPrintRepository : IFairPrintRepository
    {
        private readonly fairdatabaseContext _context;
        private readonly IMasterDataServices _masterDataServices;
        private readonly ILogger<FairPrintRepository> _logger;

        public FairPrintRepository(fairdatabaseContext context, IMasterDataServices masterDataServices, ILogger<FairPrintRepository> logger)
        {
            _context = context;
            _masterDataServices = masterDataServices;
            _logger = logger;

        }
        public async Task<List<SaleConsign>> GetSaleConsignByFairIdsAsync(List<int> fairIds)
        {
            var listSaleConsign = new List<SaleConsign>();

            using var conn = _context.Database.GetDbConnection();
            await conn.OpenAsync();

            using var cmd = conn.CreateCommand();

            var paramNames = new List<string>();
            for (int i = 0; i < fairIds.Count; i++)
            {
                string paramName = "@FairId" + i;
                paramNames.Add(paramName);

                var p = cmd.CreateParameter();
                p.ParameterName = paramName;
                p.Value = fairIds[i];
                p.DbType = DbType.Int32;
                cmd.Parameters.Add(p);
            }

            cmd.CommandText = $@"
                SELECT sc.SALES_CONSIGN_NO, 
                       CONVERT(VARCHAR, sc.CREATE_ON, 23) AS SALES_DATE, 
                       sc.SOLD_TO,
                       sch.SALES_ORG,
                       sch.DISTR_CHAN,
                       sch.DIVISION,
                       f.FAIR_START_DATE
                FROM SHEET_SALES_HEADER sh
                INNER JOIN FAIR f ON sh.FAIR_ID = f.FAIR_ID
                INNER JOIN FAIR_POINT p ON sh.POINT_ID = p.POINT_ID AND sh.FAIR_ID = p.FAIR_ID
                INNER JOIN SALES_CONSIGN_HEADER sc ON sh.HEAD_ID = sc.HEAD_ID
                LEFT JOIN SALES_CONSIGN_PRINT_HEADER sch ON sc.SALES_CONSIGN_NO = sch.SALES_NO
                WHERE sh.FAIR_ID IN ({string.Join(",", paramNames)})
                  AND p.POINT_STATUS != 'D'
                  AND sh.SHEET_STATUS != 'D'
                GROUP BY sc.SALES_CONSIGN_NO, sc.CREATE_ON, sc.SOLD_TO,
                         sch.SALES_ORG, sch.DISTR_CHAN, sch.DIVISION, f.FAIR_START_DATE
                ORDER BY sc.CREATE_ON ASC";

            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var item = new SaleConsign
                {
                    SALES_NO = reader["SALES_CONSIGN_NO"].ToString(),
                    SALES_DATE = reader["SALES_DATE"].ToString(),
                    SOLD_TO = reader["SOLD_TO"].ToString(),
                    SALES_ORG = reader["SALES_ORG"]?.ToString(),
                    DISTR_CHAN = reader["DISTR_CHAN"]?.ToString(),
                    DIVISION = reader["DIVISION"]?.ToString()
                };

                listSaleConsign.Add(item);
            }

            return listSaleConsign;
        }



        public async Task InsertHeadersAsync(IEnumerable<SalesConsignPrintHeader> headers, string empId,
            SqlConnection conn, SqlTransaction tran)
        {
            foreach (var bapiHeader in headers)
            {
              
                    var sql = @"
                INSERT INTO FCM_SALES_CONSIGN_PRINT_HEADER 
                (SALES_NO, DELIVERY_NO, SALES_ORG, DISTR_CHAN, DIVISION, SOLD_TO, PO_NUMBER, DOC_DATE,
                TOT_REQ_QTY, TOT_NET_VALUE, TOT_VAT_VALUE, MMTYPE, MOV_PR, CREATE_ON, CREATE_BY, FAIR_ID, TOT_DLV_QTY, FAIR_NAME, TOT_ISSUE_QTY, TOT_BAL_QTY, TOT_PICKUP_QTY,FAIR_STM_CODE)
                VALUES 
                (@SALES_NO, @DELIVERY_NO, @SALES_ORG, @DISTR_CHAN, @DIVISION, @SOLD_TO, @PO_NUMBER, @DOC_DATE,
                @TOT_REQ_QTY, @TOT_NET_VALUE, @TOT_VAT_VALUE, @MMTYPE, @MOV_PR, @CREATE_ON, @CREATE_BY , @FAIR_ID, @TOT_DLV_QTY, @FAIR_NAME, @TOT_ISSUE_QTY, @TOT_BAL_QTY, @TOT_PICKUP_QTY,@FAIR_STM_CODE)"
;

                using var cmd = new SqlCommand(sql, conn, tran);
                cmd.Parameters.AddWithValue("@SALES_NO", bapiHeader.SALES_NO ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@DELIVERY_NO", bapiHeader.DELIVERY_NO ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@SALES_ORG", bapiHeader.SALES_ORG ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@DISTR_CHAN", bapiHeader.DISTR_CHAN ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@DIVISION", bapiHeader.DIVISION ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@SOLD_TO", bapiHeader.SOLD_TO ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@PO_NUMBER", bapiHeader.PO_NUMBER ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@DOC_DATE", bapiHeader.DOC_DATE ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@TOT_REQ_QTY", (object?)bapiHeader.TOT_REQ_QTY ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@TOT_NET_VALUE", (object?)bapiHeader.TOT_NET_VALUE ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@TOT_VAT_VALUE", (object?)bapiHeader.TOT_VAT_VALUE ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@MMTYPE", bapiHeader.MMTYPE ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@MOV_PR", (object?)bapiHeader.MOV_PR ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@CREATE_ON", DateTime.Now);
                cmd.Parameters.AddWithValue("@CREATE_BY", empId);
                cmd.Parameters.AddWithValue("@FAIR_ID", (object?)bapiHeader.FAIR_ID ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@TOT_DLV_QTY", (object?)bapiHeader.TOT_DLV_QTY ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@FAIR_NAME", bapiHeader.FAIR_NAME ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@TOT_ISSUE_QTY", (object?)bapiHeader.TOT_ISSUE_QTY ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@TOT_BAL_QTY", (object?)bapiHeader.TOT_BAL_QTY ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@TOT_PICKUP_QTY", (object?)bapiHeader.TOT_PICKUP_QTY ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@FAIR_STM_CODE", (object?)bapiHeader.FAIR_STM_CODE ?? DBNull.Value);

                await cmd.ExecuteNonQueryAsync();
            }

        }

        public async Task InsertItemsAsync(IEnumerable<SalesConsignPrintItems> items,
            SqlConnection conn, SqlTransaction tran)
        {
            foreach (var bapiItem in items)
            {
               
                    var sql = @"
                INSERT INTO FCM_SALES_CONSIGN_PRINT_ITEM 
                (SALES_NO, SALES_ITEM, DELIVERY_NO, MATERIAL, REQ_QTY, NET_PRICE, NET_VALUE, VAT_VALUE, 
                MMTYPE, MOV_PR, PLANT, SHIP_POINT, STGE_LOC, DLV_QTY, 
                SALES_UNIT, BASE_UOM, PROFIT_CTR, ACCT_ASSGT, CREATED_BY, BUILDING, FLOOR, 
                RETAIL_PRICE, RETAIL_PRICE_INCVAT, NETPRICE_INCVAT, MATERIAL_GROUP, STPRS, PICK_LOC, ISSUE_QTY, PICKUP_QTY, BAL_QTY, PRD_BUS, PRD_BUS_DESC)
                VALUES
                (@SALES_NO, @SALES_ITEM, @DELIVERY_NO, @MATERIAL, @REQ_QTY, @NET_PRICE, @NET_VALUE, @VAT_VALUE,
                @MMTYPE, @MOV_PR, @PLANT, @SHIP_POINT, @STGE_LOC, @DLV_QTY,
                @SALES_UNIT, @BASE_UOM, @PROFIT_CTR, @ACCT_ASSGT, @CREATED_BY, @BUILDING, @FLOOR,
                @RETAIL_PRICE, @RETAIL_PRICE_INCVAT, @NETPRICE_INCVAT, @MATERIAL_GROUP, @STPRS, @PICK_LOC, @ISSUE_QTY, @PICKUP_QTY, @BAL_QTY, @PRD_BUS, @PRD_BUS_DESC)"
;

                using var cmd = new SqlCommand(sql, conn, tran);
                cmd.Parameters.AddWithValue("@SALES_NO", bapiItem.SALES_NO ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@SALES_ITEM", (object?)bapiItem.SALES_ITEM ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@DELIVERY_NO", bapiItem.DELIVERY_NO ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@MATERIAL", bapiItem.MATERIAL ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@REQ_QTY", (object?)bapiItem.REQ_QTY ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@NET_PRICE", (object?)bapiItem.NET_PRICE ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@NET_VALUE", (object?)bapiItem.NET_VALUE ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@VAT_VALUE", (object?)bapiItem.VAT_VALUE ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@MMTYPE", bapiItem.MMTYPE ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@MOV_PR", (object?)bapiItem.MOV_PR ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@PLANT", bapiItem.PLANT ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@SHIP_POINT", bapiItem.SHIP_POINT ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@STGE_LOC", bapiItem.STGE_LOC ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@DLV_QTY", (object?)bapiItem.DLV_QTY ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@SALES_UNIT", bapiItem.SALES_UNIT ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@BASE_UOM", bapiItem.BASE_UOM ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@PROFIT_CTR", bapiItem.PROFIT_CTR ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@ACCT_ASSGT", bapiItem.ACCT_ASSGT ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@CREATED_BY", bapiItem.CREATED_BY ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@BUILDING", bapiItem.BUILDING ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@FLOOR", bapiItem.FLOOR ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@RETAIL_PRICE", (object?)bapiItem.RETAIL_PRICE ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@RETAIL_PRICE_INCVAT", (object?)bapiItem.RETAIL_PRICE_INCVAT ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@NETPRICE_INCVAT", (object?)bapiItem.NETPRICE_INCVAT ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@MATERIAL_GROUP", bapiItem.MATERIAL_GROUP ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@STPRS", (object?)bapiItem.STPRS ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@PICK_LOC", bapiItem.PICK_LOC ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@ISSUE_QTY", (object?)bapiItem.ISSUE_QTY ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@PICKUP_QTY", (object?)bapiItem.PICKUP_QTY ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@BAL_QTY", (object?)bapiItem.BAL_QTY ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@PRD_BUS", bapiItem.PRD_BUS ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@PRD_BUS_DESC", bapiItem.PRD_BUS_DESC ?? (object)DBNull.Value);

                await cmd.ExecuteNonQueryAsync();
            }
              
        }

        public async Task<List<Allocation>> GetAllocationAsync(List<string> selectedBooks, List<int> fairsIds)
        {
            var results = new List<Allocation>();

            using var conn = new SqlConnection(_context.Database.GetConnectionString());
            await conn.OpenAsync();

            var bookParams = string.Join(",", selectedBooks.Select((b, i) => $"@Book{i}"));
            var fairParams = string.Join(",", fairsIds.Select((f, i) => $"@Fair{i}"));

            string sql = $@"
            WITH SoldItems AS (
                SELECT od.ITEM_SKU, SUM(ot.QTY) AS SOLD_QTY
                FROM FCM_ORDER_DETAIL_ITEM AS ot
                INNER JOIN FCM_ORDER_DETAIL AS od ON ot.ORD_DETAIL_ID = od.ORD_DETAIL_ID
                INNER JOIN FCM_FILES AS f ON od.FILE_ID = f.FILE_ID
                WHERE ot.BOOK_NO IN ({bookParams})
                  AND f.FLAG_DEL != '1' AND od.FLAG_DEL != '1'
                GROUP BY od.ITEM_SKU
            ),
            ValidConsigns AS (
                 SELECT 
                  i.*, 
                  h.FAIR_ID,    
                  h.FAIR_STM_CODE, 
                  h.SOLD_TO,
                  CONVERT(VARCHAR, sch.CREATE_ON, 23) AS SALES_DATE, 
                  ROW_NUMBER() OVER (PARTITION BY i.MATERIAL ORDER BY 
                      CASE WHEN i.PLANT = '1200' THEN 1  
                           WHEN i.PLANT = '1000' THEN 2 
                           ELSE 3 END, i.SALES_NO) AS rn
                  FROM FCM_SALES_CONSIGN_PRINT_ITEM AS i
                  INNER JOIN FCM_SALES_CONSIGN_PRINT_HEADER AS h ON i.SALES_NO = h.SALES_NO
                  INNER JOIN SALES_CONSIGN_HEADER sch ON i.SALES_NO = sch.SALES_CONSIGN_NO 
                    WHERE FAIR_ID IN ({fairParams})
            )
            SELECT 
                v.MATERIAL AS ITEM_SKU,
                v.SALES_NO,
                v.PLANT,
                v.STGE_LOC,
                v.SALES_ITEM,
                v.FAIR_ID,
	            v.FAIR_STM_CODE,
                v.SALES_DATE,
	            v.SOLD_TO,
                v.BAL_QTY
            FROM ValidConsigns v
            INNER JOIN SoldItems s ON s.ITEM_SKU = v.MATERIAL";

            using var cmd = new SqlCommand(sql, conn);

            for (int i = 0; i < selectedBooks.Count; i++)
                cmd.Parameters.AddWithValue($"@Book{i}", selectedBooks[i]);

            for (int i = 0; i < fairsIds.Count; i++)
                cmd.Parameters.AddWithValue($"@Fair{i}", fairsIds[i]);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                results.Add(new Allocation
                {
                    ITEM_SKU = reader["ITEM_SKU"].ToString(),
                    SALES_NO = reader["SALES_NO"].ToString(),
                    PLANT = reader["PLANT"].ToString(),
                    STGE_LOC = reader["STGE_LOC"].ToString(),
                    SALES_ITEM = reader["SALES_ITEM"] != DBNull.Value ? Convert.ToInt32(reader["SALES_ITEM"]) : 0,
                    QTY = reader["BAL_QTY"] == DBNull.Value ? null : Convert.ToSingle(reader["BAL_QTY"]),
                    FAIR_STM_CODE = reader["FAIR_STM_CODE"].ToString(),
                    FAIR_ID = reader["FAIR_ID"] == DBNull.Value ? 0 : Convert.ToInt32(reader["FAIR_ID"]),
                    SOLD_TO = reader["SOLD_TO"].ToString(),
                    SALES_DATE = reader["SALES_DATE"].ToString(),
                });
            }

            return results;
        }

        public async Task<List<OrderDetailDTO>> GetOrderDetailsAsync(List<string> selectedBooks, List<int> fairsIds)
        {
            var list = new List<OrderDetailDTO>();

            using var conn = new SqlConnection(_context.Database.GetConnectionString());
            await conn.OpenAsync();

            var bookParams = string.Join(",", selectedBooks.Select((b, i) => $"@Book{i}"));
            var fairParams = string.Join(",", fairsIds.Select((f, i) => $"@Fair{i}"));

            string sql = $@"
           SELECT 
                ot.BOOK_NO,
                ot.BILL_NO,
                ot.LINE_ITEM,
                od.BILL_DATE,
                od.ITEM_SKU,
                ot.QTY,
                ot.NEW_NET_PRICE_EXCVAT,
                ot.NET_PRICE_INCVAT,
                t.BILL_TAX_ID,
                f.FAIR_ID,
                f.FAIR_STATEMENT_CODE,
                f.CUSTID
            FROM FCM_ORDER_DETAIL_ITEM AS ot
            INNER JOIN FCM_ORDER_DETAIL od ON ot.ORD_DETAIL_ID = od.ORD_DETAIL_ID AND od.FLAG_DEL != '1'
            INNER JOIN FCM_FILES f ON od.FILE_ID = f.FILE_ID AND f.FLAG_DEL != '1'
            LEFT JOIN FCM_ORDER_TAX t ON ot.BOOK_NO = t.BOOK_NO AND ot.BILL_NO = t.BILL_NO AND t.FLAG_DEL != '1'
             WHERE f.FAIR_ID IN ({fairParams})
               AND ot.BOOK_NO IN ({bookParams})
              AND ot.FLAG_DEL != '1'
            ORDER BY 
                od.BILL_DATE ASC, 
                TRY_CAST(ot.BOOK_NO AS INT), 
                TRY_CAST(ot.BILL_NO AS INT);";

            using var cmd = new SqlCommand(sql, conn);

            for (int i = 0; i < selectedBooks.Count; i++)
                cmd.Parameters.AddWithValue($"@Book{i}", selectedBooks[i]);

            for (int i = 0; i < fairsIds.Count; i++)
                cmd.Parameters.AddWithValue($"@Fair{i}", fairsIds[i]);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new OrderDetailDTO
                {
                    BOOK_NO = reader["BOOK_NO"].ToString(),
                    BILL_NO = reader["BILL_NO"].ToString(),
                    LINE_ITEM = reader["LINE_ITEM"] as int?,
                    BILL_DATE = reader["BILL_DATE"] == DBNull.Value ? null : Convert.ToDateTime(reader["BILL_DATE"]),
                    ITEM_SKU = reader["ITEM_SKU"].ToString(),
                    QTY = reader["QTY"] as int?,
                    NEW_NET_PRICE_EXCVAT = reader["NEW_NET_PRICE_EXCVAT"] as decimal?,
                    BILL_TAX_ID = reader["BILL_TAX_ID"].ToString(),
                    CUSTID = reader["CUSTID"].ToString(),
                    FAIR_STATEMENT_CODE = reader["FAIR_STATEMENT_CODE"].ToString(),
                    NET_PRICE_INCVAT = reader["NET_PRICE_INCVAT"] as decimal?,
                });
            }

            return list;
        }

        public async Task<List<string>> GetDistinctCustIdsByFairIdsAsync(List<int> fairIds)
        {
            var custIds = new List<string>();

            using var conn = new SqlConnection(_context.Database.GetConnectionString());
            await conn.OpenAsync();

            using var cmd = conn.CreateCommand();

            var fairIdParams = fairIds.Select((id, index) => new SqlParameter($"@FairId{index}", id)).ToList();

            cmd.CommandText = $@"
        SELECT DISTINCT CUSTID 
        FROM FCM_FILES
        WHERE FAIR_ID IN ({string.Join(",", fairIdParams.Select(p => p.ParameterName))})";

            cmd.Parameters.AddRange(fairIdParams.ToArray());

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                custIds.Add(reader["CUSTID"].ToString());

            return custIds;
        }

        public async Task DeleteFairPrintDataByFairIdsAsync(List<int> fairsIds, SqlConnection conn, SqlTransaction tran)
        {
            string ids = string.Join(",", fairsIds);
            var delItems = new SqlCommand($@"
                DELETE FROM FCM_SALES_CONSIGN_PRINT_ITEM 
                WHERE SALES_NO IN (
                    SELECT SALES_NO 
                    FROM FCM_SALES_CONSIGN_PRINT_HEADER 
                    WHERE FAIR_ID IN ({ids})
                )", conn, tran);

            await delItems.ExecuteNonQueryAsync();

            var delHeaders = new SqlCommand($@"
                DELETE FROM FCM_SALES_CONSIGN_PRINT_HEADER 
                WHERE FAIR_ID IN ({ids})", conn, tran);

            await delHeaders.ExecuteNonQueryAsync();
        }

        public async Task<List<FairDataDTO>> GetOrderTaxByBooksAndFairsAsync(List<string> selectedBooks, List<int> fairsIds)
        {
            var orders = new List<FairDataDTO>();

            using var conn = new SqlConnection(_context.Database.GetConnectionString());
            await conn.OpenAsync();

            using var cmd = conn.CreateCommand();

            var bookParams = string.Join(",", selectedBooks.Select((b, i) => $"@Book{i}"));
            var fairParams = string.Join(",", fairsIds.Select((f, i) => $"@Fair{i}"));

            cmd.CommandText = $@"
                    SELECT t.BOOK_NO, t.BILL_NO, t.BILL_DATE, t.BILL_TAX_ID,
                           t.CUSTOMER_ID_CARD, t.EMP_ID, t.TOTAL_NETAMT_INCVAT,
                           t.VAT_AMT, t.TOTAL_NETAMT_EXCVAT, t.TOTAL_QTY,
                           t.CUST_TEL, t.CUST_NAME, t.CUST_ADDR, t.CUST_POST,
                           f.FAIR_ID, f.FAIR_STATEMENT_CODE, f.CUSTID
                    FROM FCM_ORDER_TAX t
                    INNER JOIN FCM_FILES f ON t.FILE_ID = f.FILE_ID
                    WHERE f.FAIR_ID IN ({fairParams})
                      AND t.BOOK_NO IN ({bookParams})
                      AND f.FLAG_DEL = '0' AND t.FLAG_DEL = '0'
                    ORDER BY TRY_CAST(t.BOOK_NO AS INT), TRY_CAST(t.BILL_NO AS INT)";

            for (int i = 0; i < selectedBooks.Count; i++)
                cmd.Parameters.AddWithValue($"@Book{i}", selectedBooks[i]);

            for (int i = 0; i < fairsIds.Count; i++)
                cmd.Parameters.AddWithValue($"@Fair{i}", fairsIds[i]);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                orders.Add(new FairDataDTO
                {
                    BOOK_NO = reader["BOOK_NO"].ToString(),
                    BILL_NO = reader["BILL_NO"].ToString(),
                    BILL_DATE = reader["BILL_DATE"] as DateTime?,
                    BILL_TAX_ID = reader["BILL_TAX_ID"].ToString(),
                    CUSTOMER_ID_CARD = reader["CUSTOMER_ID_CARD"].ToString(),
                    EMP_ID = reader["EMP_ID"].ToString(),
                    TOTAL_NETAMT_INCVAT = reader["TOTAL_NETAMT_INCVAT"] as decimal?,
                    VAT_AMT = reader["VAT_AMT"] as decimal?,
                    TOTAL_NETAMT_EXCVAT = reader["TOTAL_NETAMT_EXCVAT"] as decimal?,
                    TOTAL_QTY = reader["TOTAL_QTY"] as int?,
                    CUST_TEL = reader["CUST_TEL"].ToString(),
                    CUST_NAME = reader["CUST_NAME"].ToString(),
                    CUST_ADDR = reader["CUST_ADDR"].ToString(),
                    CUST_POST = reader["CUST_POST"].ToString(),
                    CUSTID = reader["CUSTID"].ToString()
                });
            }

            return orders;
        }

        public async Task<Dictionary<(int FairId, string BookNo), (decimal SumQty, decimal SumNetPriceIncvat)>> GetSumOrderByFairAndBookAsync(
    List<int> fairIds, List<string> bookNos, SqlConnection conn, SqlTransaction tran)
        {
            var result = new Dictionary<(int, string), (decimal, decimal)>();

            if (!fairIds.Any() || !bookNos.Any()) return result;

            var fairIdParams = fairIds.Select((f, i) => $"@Fair{i}").ToArray();
            var bookNoParams = bookNos.Select((b, i) => $"@Book{i}").ToArray();

            string fairIdIn = string.Join(",", fairIdParams);
            string bookNoIn = string.Join(",", bookNoParams);

            using var cmd = new SqlCommand($@"
                SELECT f.FAIR_ID,
                       od.BOOK_NO,
                       SUM(od.TOTAL_QTY) AS SUM_QTY,
                       SUM(od.NETPRICE_INCVAT * od.TOTAL_QTY) AS SUM_NETPRICE_INCVAT
                FROM FCM_ORDER_DETAIL od
                INNER JOIN FCM_FILES f ON od.FILE_ID = f.FILE_ID
                WHERE f.FAIR_ID IN ({fairIdIn})
                  AND od.BOOK_NO IN ({bookNoIn})
                  AND f.FLAG_DEL = '0' AND od.FLAG_DEL = '0'
                  AND (od.BILL_STATUS IS NULL OR od.BILL_STATUS != 'cancelled')
                GROUP BY f.FAIR_ID, od.BOOK_NO
            ", conn, tran);

            for (int i = 0; i < fairIds.Count; i++)
                cmd.Parameters.AddWithValue(fairIdParams[i], fairIds[i]);

            for (int i = 0; i < bookNos.Count; i++)
                cmd.Parameters.AddWithValue(bookNoParams[i], bookNos[i]);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                int fairId = Convert.ToInt32(reader["FAIR_ID"]);
                string bookNo = reader["BOOK_NO"].ToString();
                decimal sumQty = reader["SUM_QTY"] != DBNull.Value ? Convert.ToDecimal(reader["SUM_QTY"]) : 0;
                decimal sumNet = reader["SUM_NETPRICE_INCVAT"] != DBNull.Value ? Convert.ToDecimal(reader["SUM_NETPRICE_INCVAT"]) : 0;

                result[(fairId, bookNo)] = (sumQty, sumNet);
            }

            return result;
        }

        public async Task<Dictionary<(int FairId, string BookNo), (decimal SumQty, decimal SumNetPriceIncvat)>> GetSumTaxByFairAndBookAsync(
 List<int> fairIds, List<string> bookNos, SqlConnection conn, SqlTransaction tran)
        {
            var result = new Dictionary<(int, string), (decimal, decimal)>();

            if (!fairIds.Any() || !bookNos.Any()) return result;

            var fairIdParams = fairIds.Select((f, i) => $"@Fair{i}").ToArray();
            var bookNoParams = bookNos.Select((b, i) => $"@Book{i}").ToArray();

            string fairIdIn = string.Join(",", fairIdParams);
            string bookNoIn = string.Join(",", bookNoParams);

            using var cmd = new SqlCommand($@"
                SELECT 
                    f.FAIR_ID,
                    ot.BOOK_NO,
                    SUM(ot.TOTAL_QTY) AS SUM_QTY,
                    SUM(ot.TOTAL_NETAMT_INCVAT) AS SUM_NETPRICE_INCVAT
                FROM FCM_ORDER_TAX AS ot
                    INNER JOIN FCM_FILES f ON ot.FILE_ID = f.FILE_ID
                WHERE f.FAIR_ID IN ({fairIdIn})
                    AND ot.BOOK_NO IN ({bookNoIn})
                    AND F.FLAG_DEL = '0' AND ot.FLAG_DEL = '0'
                GROUP BY f.FAIR_ID, ot.BOOK_NO

            ", conn, tran);

            for (int i = 0; i < fairIds.Count; i++)
                cmd.Parameters.AddWithValue(fairIdParams[i], fairIds[i]);

            for (int i = 0; i < bookNos.Count; i++)
                cmd.Parameters.AddWithValue(bookNoParams[i], bookNos[i]);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                int fairId = Convert.ToInt32(reader["FAIR_ID"]);
                string bookNo = reader["BOOK_NO"].ToString();
                decimal sumQty = reader["SUM_QTY"] != DBNull.Value ? Convert.ToDecimal(reader["SUM_QTY"]) : 0;
                decimal sumNet = reader["SUM_NETPRICE_INCVAT"] != DBNull.Value ? Convert.ToDecimal(reader["SUM_NETPRICE_INCVAT"]) : 0;

                result[(fairId, bookNo)] = (sumQty, sumNet);
            }

            return result;
        }
        public async Task<int> SaveDownloadTextAsync(List<dynamic> updatedOrderDetails,List<int> fairsIds,string empId, decimal totalQtyTempAll, decimal totalNetPriceExcvatTempAll, decimal totalNetPriceIncvatTempAll, decimal totalVatTempAll,
            SqlConnection conn,SqlTransaction tran)
        {
            string bookNosCombined = string.Join(",", updatedOrderDetails.Select(x => (string)x.BOOK_NO).Distinct());
            string fairIdsCombined = string.Join(",", fairsIds);
            string salesNos = string.Join(",", updatedOrderDetails.Select(x => (string)x.SALES_NO).Distinct());
            string custId = updatedOrderDetails.Select(x => (string)x.CUSTID).FirstOrDefault() ?? "Unknown";
            string fairCode = updatedOrderDetails.Select(x => (string)x.FAIR_STATEMENT_CODE).FirstOrDefault() ?? "Unknown";

            int headId = 0;
            try
            {
                using (var cmd = new SqlCommand(@"
        INSERT INTO FCM_DOWNLOADTEXT_HEADER
        (FAIR_ID, SALES_NO, BOOK_NO, TOT_QTY, TOT_NET_PRICE_EXCVAT, TOT_NET_PRICE_INCVAT, TOT_VAT, CREATED_BY, CREATE_ON, FAIR_STATEMENT_CODE, CUST_ID)
        OUTPUT INSERTED.HEAD_ID
        VALUES (@FAIR_ID, @SALES_NO, @BOOK_NO, @TOT_QTY, @TOT_EXC, @TOT_INC, @TOT_VAT, @EMPID, @NOW, @FAIRC, @CUST)",
           conn, tran))
                {
                    cmd.Parameters.AddWithValue("@FAIR_ID", fairIdsCombined);
                    cmd.Parameters.AddWithValue("@SALES_NO", salesNos);
                    cmd.Parameters.AddWithValue("@BOOK_NO", bookNosCombined);
                    cmd.Parameters.AddWithValue("@TOT_QTY", totalQtyTempAll);
                    cmd.Parameters.AddWithValue("@TOT_EXC", totalNetPriceExcvatTempAll);
                    cmd.Parameters.AddWithValue("@TOT_INC", totalNetPriceIncvatTempAll);
                    cmd.Parameters.AddWithValue("@TOT_VAT", totalVatTempAll);
                    cmd.Parameters.AddWithValue("@EMPID", empId);
                    cmd.Parameters.AddWithValue("@NOW", DateTime.Now);
                    cmd.Parameters.AddWithValue("@FAIRC", fairCode);
                    cmd.Parameters.AddWithValue("@CUST", custId);

                    headId = (int)await cmd.ExecuteScalarAsync();
                }


                foreach (var d in updatedOrderDetails)
                {
                    using (var cmd = new SqlCommand(@"
            INSERT INTO FCM_DOWNLOADTEXT_ITEM
            (BOOK_NO, BILL_NO, LINE_ITEM, BILL_DATE, PLANT, STGE_LOC, ITEM_SKU, QTY, NET_PRICE_EXCVAT, SALES_NO, HEAD_ID)
            VALUES (@BOOK, @BILL, @LINE, @DATE, @PLANT, @STGE, @SKU, @QTY, @NETEXC, @SALES, @HEAD)",
                        conn, tran))
                    {
                        cmd.Parameters.AddWithValue("@BOOK", d.BOOK_NO ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@BILL", d.BILL_NO ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@LINE", d.LINE_ITEM ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@DATE", d.BILL_DATE ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@PLANT", d.PLANT ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@STGE", d.STGE_LOC ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@SKU", d.ITEM_SKU ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@QTY", d.QTY ?? 0);
                        cmd.Parameters.AddWithValue("@NETEXC", d.NEW_NET_PRICE_EXCVAT ?? 0);
                        cmd.Parameters.AddWithValue("@SALES", d.SALES_NO ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@HEAD", headId);

                        await cmd.ExecuteNonQueryAsync();
                    }
                }

                return headId;
            }
            catch (Exception ex)
            {

            try
            {
                tran?.Rollback();
            }
            catch
            {
                _logger.LogError(ex, "Error saving download text");
            }
                throw new Exception("Error in SaveDownloadTextAsync: " + ex.Message, ex);
            }
        }
    }     
}
