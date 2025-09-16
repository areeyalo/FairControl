using System.Globalization;
using System.Text.RegularExpressions;
using System.Text;
using System.Xml.Linq;
using FairControlManagement.DTO;
using FairControlManagement.Models;
using FairControlManagement.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using static System.Net.WebRequestMethods;
using System.Data;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Humanizer;
using Microsoft.CodeAnalysis.Elfie.Serialization;
using NuGet.Packaging.Signing;

namespace FairControlManagement.Controllers
{
    public class DownloadController : Controller
    {
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<DownloadController> _logger;
        private readonly fairdatabaseContext _context;
        private readonly fairexpensedatabaseContext _dbcontext;
        private readonly AuthenServices _authenService;
        private readonly LogServices _logService;
        private readonly LoadDataServices _loadDataServices;


        public DownloadController(ILogger<DownloadController> logger, fairdatabaseContext context, fairexpensedatabaseContext dbcontext, LogServices logService, AuthenServices authenService, LoadDataServices loadDataServices, IWebHostEnvironment env)
        {
            _env = env;
            _context = context;
            _logger = logger;
            _dbcontext = dbcontext;
            _authenService = authenService;
            _logService = logService;
            _loadDataServices = loadDataServices;
        }
        public ActionResult Index()
        {
            var userProfile = HttpContext.Session.GetString("UserProfile");
            if (string.IsNullOrEmpty(userProfile))
            {
                return RedirectToAction("Index", "Login");
            }

            string selectedRole = HttpContext.Session.GetString("SelectedRole");
            if (string.IsNullOrEmpty(selectedRole) || !(selectedRole == "1" || selectedRole == "2"))
            {
                HttpContext.Session.Remove("SelectedRole");
                HttpContext.Session.Remove("SelectedRoleName");
                return RedirectToAction("Index", "Role");
            }

            string rolesJson = HttpContext.Session.GetString("Roles");
            List<int> roleIds = rolesJson != null ? JsonConvert.DeserializeObject<List<int>>(rolesJson) : new List<int>();

            if (roleIds.Contains(1) || roleIds.Contains(2))
            {
                DateTime startDate = DateTime.Now.AddMonths(-1);
                DateTime endDate = DateTime.Now;

         
                var fairDataList = _context.FairData
                    .Where(f => f.FAIR_START_DATE >= startDate && f.FAIR_END_DATE <= endDate)
                    .ToList();

               
                var statementDict = _dbcontext.MasFair
                    .Where(c => c.FLAG_STATUS == "A")
                    .ToDictionary(
                        c => c.FAIR_CODE.Trim().ToLower(),
                        c => c.FAIR_NAME
                    );

                
                var approvedUploads = _context.UploadsFile
                    .Where(u => u.FLAG_DEL == "0" )
                     .Select(u => new { u.FAIR_STATEMENT_CODE, u.FAIR_ID })
                    .Distinct()
                    .ToList();

                var fairs = fairDataList
                     .Where(f => approvedUploads.Any(a =>
                                     a.FAIR_STATEMENT_CODE == f.FAIR_STATEMENT_CODE
                                  && a.FAIR_ID == f.FAIR_ID)
                                 && f.FAIR_START_DATE >= startDate
                                 && f.FAIR_END_DATE <= endDate)
                     .Select(f =>
                     {
                         var key = (f.FAIR_STATEMENT_CODE ?? "").Trim().ToLower();
                         string fairName = statementDict.ContainsKey(key)
                             ? (!string.IsNullOrEmpty(statementDict[key]) ? statementDict[key] : "-")
                             : "-";

                         return new SelectListItem
                         {
                             Value = f.FAIR_STATEMENT_CODE ?? "-",
                             Text = statementDict.ContainsKey(key)
                                 ? $"{f.FAIR_STATEMENT_CODE} - {fairName}"
                                 : f.FAIR_STATEMENT_CODE ?? "-"
                         };
                     })
                     .OrderByDescending(f => f.Text)
                     .ToList();


                UploadFairData response = new UploadFairData
                {
                    selectFairItems = fairs
                };
                ViewBag.StartDate = startDate.ToString("dd/MM/yyyy");
                ViewBag.EndDate = endDate.ToString("dd/MM/yyyy");
                ViewBag.FairList = fairs;
                
             
                return View("Index", response);
            }
            else
            {
                return RedirectToAction("Index", "Login");
            }
        }

        public IActionResult Search(DateTime? startDate = null, DateTime? endDate = null,string fairStatementCode = "")
        {
            var fairDataWithDates = (from uploadFile in _context.UploadsFile
                                     join fair in _context.FairData
                                     on uploadFile.FAIR_ID equals fair.FAIR_ID
                                     where uploadFile.FLAG_DEL == "0"
                                          
                                     select new
                                     {
                                         fair.FAIR_STATEMENT_CODE,
                                         fair.FAIR_START_DATE,
                                         fair.FAIR_END_DATE
                                     })
                                     .ToList();

            if (startDate.HasValue && endDate.HasValue)
            {
                fairDataWithDates = fairDataWithDates
                    .Where(f => f.FAIR_START_DATE >= startDate.Value && f.FAIR_END_DATE <= endDate.Value)
                    .ToList();
            }
            else if (startDate.HasValue)
            {
                fairDataWithDates = fairDataWithDates
                    .Where(f => f.FAIR_START_DATE >= startDate.Value)
                    .ToList();
            }
            else if (endDate.HasValue)
            {
                fairDataWithDates = fairDataWithDates
                    .Where(f => f.FAIR_END_DATE <= endDate.Value)
                    .ToList();
            }

          
            var statementDict = _dbcontext.MasFair
                .Where(c => c.FLAG_STATUS == "A")
                .ToDictionary(
                    c => c.FAIR_CODE.Trim().ToLower(),
                    c => c.FAIR_NAME
                );

           
            var fairs = fairDataWithDates
                .GroupBy(f => f.FAIR_STATEMENT_CODE)
                .Select(g => g.First())
                .OrderByDescending(f => f.FAIR_END_DATE)
                .Select(f => {
                    var key = (f.FAIR_STATEMENT_CODE ?? "").Trim().ToLower();
                    string fairName = statementDict.ContainsKey(key)
                        ? (!string.IsNullOrEmpty(statementDict[key]) ? statementDict[key] : "-")
                        : "-";

                    return new SelectListItem
                    {
                        Value = f.FAIR_STATEMENT_CODE ?? "-",
                        Text = statementDict.ContainsKey(key)
                            ? $"{f.FAIR_STATEMENT_CODE} - {fairName}"
                            : (f.FAIR_STATEMENT_CODE ?? "-")
                    };
                })
                .ToList();


            UploadFairData response = new UploadFairData
            {
                selectFairItems = fairs
            };

            ViewBag.FairList = fairs;
            ViewBag.StartDate = startDate?.ToString("dd/MM/yyyy");
            ViewBag.EndDate = endDate?.ToString("dd/MM/yyyy");
            ViewBag.SelectedFairCode = fairStatementCode;

            return View("Index", response);
        }

        public async Task<ActionResult> SelectFairStatementCode(int fairId, string fairStatementCode,string startDate = null, string endDate = null)
        {
            try
            {
                DateTime? start = null;
                DateTime? end = null;
               
                if (!DateTime.TryParseExact(startDate, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime startParsed))
                {
                    startParsed = DateTime.Now.AddMonths(-1);
                }
                start = startParsed;

                if (!DateTime.TryParseExact(endDate, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime endParsed))
                {
                    endParsed = DateTime.Now;
                }
                end = endParsed;

                var fairDataWithDates = (from uploadFile in _context.UploadsFile
                                         join fair in _context.FairData
                                         on uploadFile.FAIR_ID equals fair.FAIR_ID
                                         where uploadFile.FLAG_DEL == "0"
                                               
                                         select new
                                         {
                                             fair.FAIR_STATEMENT_CODE,
                                             fair.FAIR_START_DATE,
                                             fair.FAIR_END_DATE
                                         })
                                                   .ToList();
                if (start.HasValue && end.HasValue)
                {
                    fairDataWithDates = fairDataWithDates
                        .Where(f => f.FAIR_START_DATE >= start.Value && f.FAIR_END_DATE <= end.Value)
                        .ToList();
                }
                else if (start.HasValue)
                {
                    fairDataWithDates = fairDataWithDates.Where(f => f.FAIR_START_DATE >= start.Value).ToList();
                }
                else if (end.HasValue)
                {
                    fairDataWithDates = fairDataWithDates.Where(f => f.FAIR_END_DATE <= end.Value).ToList();
                }

           

                 var statementDict = _dbcontext.MasFair
                .Where(c => c.FLAG_STATUS == "A")
                .ToDictionary(
                    c => c.FAIR_CODE.Trim().ToLower(),
                    c => c.FAIR_NAME
                );
           
                var fairs = fairDataWithDates
                    .GroupBy(f => f.FAIR_STATEMENT_CODE)
                    .Select(g => g.First())
                    .OrderByDescending(f => f.FAIR_END_DATE)
                    .Select(f => {
                        var key = (f.FAIR_STATEMENT_CODE ?? "").Trim().ToLower();
                        string fairName = statementDict.ContainsKey(key)
                            ? (!string.IsNullOrEmpty(statementDict[key]) ? statementDict[key] : "-")
                            : "-";

                        return new SelectListItem
                        {
                            Value = f.FAIR_STATEMENT_CODE ?? "-",
                            Text = statementDict.ContainsKey(key)
                                ? $"{f.FAIR_STATEMENT_CODE} - {fairName}"
                                : (f.FAIR_STATEMENT_CODE ?? "-")
                        };
                    })
                    .ToList();

                var fairDescDict = _context.FairData
                 .Where(f => f.FAIR_STATEMENT_CODE == fairStatementCode)
                 .ToDictionary(f => f.FAIR_ID, f => f.FAIR_DESC);

                var customers = _dbcontext.MasCust
                .Where(c => c.FLAG_STATUS == "A")
                .Select(c => new { c.CUST_ID, c.CUST_NAME })
                .ToList();

                var fairDataTable = _context.UploadsFile
                       .Where(f => f.FLAG_DEL == "0"
                                && f.FAIR_STATEMENT_CODE == fairStatementCode)
                       .ToList()
                       .GroupBy(f => f.FAIR_ID)
                       .Select(group =>
                       {
                           var firstFile = group.FirstOrDefault();
                           if (firstFile == null) return null;

                           var codeKey = (firstFile.FAIR_STATEMENT_CODE ?? "").Trim().ToLower();
                           var fairName = statementDict.ContainsKey(codeKey) ? statementDict[codeKey] : string.Empty;

                           var cust = customers.FirstOrDefault(c => c.CUST_ID == firstFile.CUSTID);

                           var fairDesc = fairDescDict.ContainsKey(firstFile.FAIR_ID ?? 0)
                                         ? fairDescDict[firstFile.FAIR_ID ?? 0]
                                         : "-";


                           var bookNoStep10List = group.Where(f => f.STEP_ID == 10).Select(f => f.BOOK_NO).Distinct().ToList();
                           var bookNoStep20List = group.Where(f => f.STEP_ID == 20).Select(f => f.BOOK_NO).Distinct().ToList();

                           string bookNoStep10 = string.Join(",", bookNoStep10List);
                           string bookNoStep20 = string.Join(",", bookNoStep20List);

                           int fairIdValue = firstFile.FAIR_ID ?? 0;

                           int downloadCount = 0;
                           if (firstFile.FAIR_ID.HasValue)
                           {
                               string searchText = "DOWNLOAD FAIRID: " + fairIdValue;

                               downloadCount = _context.Logs.Count(l =>
                                   l.LOG_ACTION == "DOWNLOAD" &&
                                   l.LOG_DETAIL.Contains(searchText));
                           }


                           return new FairDataDTO
                           {
                               FAIR_ID = firstFile.FAIR_ID ?? 0,
                               FAIR_STATEMENT_CODE =
                                 string.IsNullOrEmpty(firstFile.FAIR_STATEMENT_CODE)
                                 ? fairName
                                 : string.IsNullOrEmpty(fairName)
                                 ? firstFile.FAIR_STATEMENT_CODE
                                 : $"{firstFile.FAIR_STATEMENT_CODE} - {fairName}",

                               CUSTID = cust != null
                                   ? $"{firstFile.CUSTID} - {cust.CUST_NAME}"
                                   : (firstFile.CUSTID ?? string.Empty),
                               CUSTNO = cust != null
                                   ? $"{firstFile.CUSTID} "
                                   : (firstFile.CUSTID ?? string.Empty),

                               FAIR_DESC = $"{firstFile.FAIR_ID} - {fairDesc}",

                               BOOK_NO_STEP10 = string.IsNullOrEmpty(bookNoStep10) ? "-" : bookNoStep10,
                               BOOK_NO_STEP20 = string.IsNullOrEmpty(bookNoStep20) ? "-" : bookNoStep20,

                               DOWNLOADCOUNT = downloadCount
                           };
                       })
                       .Where(f => f != null)
                       .ToList();


                UploadFairData response = new UploadFairData
                {
                    selectFairItems = fairs,
                    FairData = fairDataTable,
                    SelectFairStatementCode = fairStatementCode

                };

                ViewBag.StartDate = startDate;
                ViewBag.EndDate = endDate;
                ViewBag.SelectedFairCode = fairStatementCode;


                return View("Index", response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching fair data");
                return View("Index", new UploadFairData
                {
                    selectFairItems = new List<SelectListItem>(),
                    FairData = new List<FairDataDTO>()
                });
            }
        }

      
        [HttpPost]
        public async Task<IActionResult> DownloadFiles(string SaveForm, string selectedFairId)
        {
            string empId = HttpContext.Session.GetString("EMP_ID") ?? "Unknown";
            string url = HttpContext.Request.Path;
            string ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            string sap_url = "http://twcdev.wacoal.co.th:8000/sap/bc/srt/rfc/sap/Z_WS_TWC_SD_FAIR_PRINT?sap-client=500";
            string username = "twcpgm";
            string password = "Pgm@052025";
            string errorMsg = string.Empty;

            try
            {

                var fairsIds = selectedFairId.Split(',')
                                            .Select(c => c.Trim())
                                            .Where(c => int.TryParse(c, out _))
                                            .Select(int.Parse)
                                            .ToList();

               
                //ดึง SalesConsignNo 
                var salesConsignNos = new List<string>();
                List<SaleConsign> listSaleConsign = new List<SaleConsign>();
                using (var conn = _context.Database.GetDbConnection())
                {
                    await conn.OpenAsync();
                    using (var cmd = conn.CreateCommand())
                    {
                       
                        var parameters = new List<string>();
                        for (int i = 0; i < fairsIds.Count; i++)
                        {
                            string paramName = "@FairId" + i;
                            parameters.Add(paramName);

                            var p = cmd.CreateParameter();
                            p.ParameterName = paramName;
                            p.Value = fairsIds[i];
                            p.DbType = System.Data.DbType.Int32;  
                            cmd.Parameters.Add(p);
                        }


                        cmd.CommandText = $@"
                             SELECT sch.SALES_CONSIGN_NO, convert(varchar, sch.CREATE_ON, 23) AS SALES_DATE, sch.SOLD_TO
                         FROM SHEET_SALES_HEADER as sh
                      INNER JOIN FAIR as f ON sh.FAIR_ID = f.FAIR_ID
                      INNER JOIN FAIR_POINT as p ON sh.POINT_ID = p.POINT_ID AND sh.FAIR_ID = p.FAIR_ID
                      INNER JOIN SALES_CONSIGN_HEADER as sch ON sh.HEAD_ID = sch.HEAD_ID
                      WHERE sh.FAIR_ID IN ({string.Join(",", parameters)})
                        AND p.POINT_STATUS != 'D'
                        AND sh.SHEET_STATUS != 'D'
                      GROUP BY sch.SALES_CONSIGN_NO,sch.CREATE_ON,sch.SOLD_TO
                      ORDER BY sch.CREATE_ON ASC";

                    
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                SaleConsign response = new SaleConsign();
                                response.SALES_NO = reader["SALES_CONSIGN_NO"].ToString();
                                response.SALES_DATE = reader["SALES_DATE"].ToString();
                                response.SOLD_TO = reader["SOLD_TO"].ToString();
                                listSaleConsign.Add(response);
                                salesConsignNos.Add(reader["SALES_CONSIGN_NO"].ToString());
                           
                            }
                        }
                    }
                }
                if (!salesConsignNos.Any())
                {
                    TempData["ErrorMessage"] = "ไม่พบข้อมูล SaleConsign สำหรับ FairId ที่เลือก";
                    return RedirectToAction("Index");
                }


                //Call SAP BAPI

                var fairPrintData = _loadDataServices.GetDataFairPrint(
    sap_url, username, password, salesConsignNos, listSaleConsign,ref errorMsg);

                if (fairPrintData == null|| fairPrintData.OrderHeaders == null || !fairPrintData.OrderHeaders.Any() || fairPrintData.OrderItems == null || !fairPrintData.OrderItems.Any())
                {
                    TempData["ErrorMessage"] = "ไม่พบข้อมูลจาก SAP ";
                    return RedirectToAction("Index");
                }

              
                    using (var conn = new SqlConnection(_context.Database.GetConnectionString()))
                    {
                        await conn.OpenAsync();
                        using (var transaction = conn.BeginTransaction())
                        {
                            try
                            {
                                // Insert Header
                                foreach (var bapiHeader in fairPrintData.OrderHeaders)
                                {
                                    var sqlHeader = @"
                                INSERT INTO FCM_SALES_CONSIGN_PRINT_HEADER 
                                (SALES_NO, DELIVERY_NO, SALES_ORG, DISTR_CHAN, DIVISION, SOLD_TO, PO_NUMBER, DOC_DATE,
                                 TOT_REQ_QTY, TOT_NET_VALUE, TOT_VAT_VALUE, MMTYPE, MOV_PR, CREATE_ON, CREATE_BY, FAIR_ID, TOT_DLV_QTY, RESP_GRP, FAIR_NAME, TOT_ISSUE_QTY, TOT_BAL_QTY, TOT_PICKUP_QTY)
                                VALUES 
                                (@SALES_NO, @DELIVERY_NO, @SALES_ORG, @DISTR_CHAN, @DIVISION, @SOLD_TO, @PO_NUMBER, @DOC_DATE,
                                 @TOT_REQ_QTY, @TOT_NET_VALUE, @TOT_VAT_VALUE, @MMTYPE, @MOV_PR, @CREATE_ON, @CREATE_BY , @FAIR_ID, @TOT_DLV_QTY, @RESP_GRP, @FAIR_NAME, @TOT_ISSUE_QTY, @TOT_BAL_QTY, @TOT_PICKUP_QTY)";

                                    using (var cmd = new SqlCommand(sqlHeader, conn, transaction))
                                    {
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
                                        cmd.Parameters.AddWithValue("@FAIR_ID", bapiHeader.FAIR_ID ?? (object)DBNull.Value);
                                        cmd.Parameters.AddWithValue("@TOT_DLV_QTY", (object?)bapiHeader.TOT_DLV_QTY ?? DBNull.Value);
                                        cmd.Parameters.AddWithValue("@RESP_GRP", bapiHeader.RESP_GRP ?? (object)DBNull.Value);
                                        cmd.Parameters.AddWithValue("@FAIR_NAME", bapiHeader.FAIR_NAME ?? (object)DBNull.Value);
                                        cmd.Parameters.AddWithValue("@TOT_ISSUE_QTY", (object?)bapiHeader.TOT_ISSUE_QTY ?? DBNull.Value);
                                        cmd.Parameters.AddWithValue("@TOT_BAL_QTY", (object?)bapiHeader.TOT_BAL_QTY ?? DBNull.Value);
                                        cmd.Parameters.AddWithValue("@TOT_PICKUP_QTY", (object?)bapiHeader.TOT_PICKUP_QTY ?? DBNull.Value);
                                        cmd.Parameters.AddWithValue("@FAIR_STM_CODE", (object?)bapiHeader.FAIR_STM_CODE ?? DBNull.Value);


                                        await cmd.ExecuteNonQueryAsync();
                                    }
                                }

                                // Insert Items
                                foreach (var bapiItem in fairPrintData.OrderItems)
                                {
                                    var sqlItem = @"
                                INSERT INTO FCM_SALES_CONSIGN_PRINT_ITEM 
                                (SALES_NO, SALES_ITEM, DELIVERY_NO, MATERIAL, REQ_QTY, NET_PRICE, NET_VALUE, VAT_VALUE, 
                                 MMTYPE, MOV_PR, PLANT, SHIP_POINT, VAL_TYPE, STGE_LOC, DLV_QTY, 
                                 SALES_UNIT, BASE_UOM, PROFIT_CTR, ACCT_ASSGT, CREATED_BY, BUILDING, FLOOR, 
                                 RETAIL_PRICE, RETAIL_PRICE_INCVAT, NETPRICE_INCVAT, MATERIAL_GROUP, STPRS, PICK_LOC, ISSUE_QTY, PICKUP_QTY, BAL_QTY, PRD_BUS, PRD_BUS_DESC)
                                VALUES
                                (@SALES_NO, @SALES_ITEM, @DELIVERY_NO, @MATERIAL, @REQ_QTY, @NET_PRICE, @NET_VALUE, @VAT_VALUE,
                                 @MMTYPE, @MOV_PR, @PLANT, @SHIP_POINT, @VAL_TYPE, @STGE_LOC, @DLV_QTY,
                                 @SALES_UNIT, @BASE_UOM, @PROFIT_CTR, @ACCT_ASSGT, @CREATED_BY, @BUILDING, @FLOOR,
                                 @RETAIL_PRICE, @RETAIL_PRICE_INCVAT, @NETPRICE_INCVAT, @MATERIAL_GROUP, @STPRS, @PICK_LOC, @ISSUE_QTY, @PICKUP_QTY, @BAL_QTY, @PRD_BUS, @PRD_BUS_DESC)";

                                    using (var cmd = new SqlCommand(sqlItem, conn, transaction))
                                    {
                                        cmd.Parameters.AddWithValue("@SALES_NO", bapiItem.SALES_NO ?? (object)DBNull.Value);
                                        cmd.Parameters.AddWithValue("@SALES_ITEM", bapiItem.SALES_ITEM ?? (object)DBNull.Value);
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
                                        cmd.Parameters.AddWithValue("@VAL_TYPE", bapiItem.VAL_TYPE ?? (object)DBNull.Value);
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
                                        cmd.Parameters.AddWithValue("@MATERIAL_GROUP", bapiItem.MATKL ?? (object)DBNull.Value);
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

                                await transaction.CommitAsync();
                            }
                     
                            catch (Exception ex)
                            {
                                await transaction.RollbackAsync();
                                TempData["ErrorMessage"] = "เกิดข้อผิดพลาด: " + ex.Message;
                                return RedirectToAction("Index");
                            }

                        }
                    }
                


                //หา sale ทั้งหมดที่เปิดจาก SKU หลังขาย
                var allocations = new List<Allocation>();

                using (var conn = new SqlConnection(_context.Database.GetConnectionString()))
                {
                    await conn.OpenAsync();
                    var ids = string.Join(",", fairsIds);

                    string sqlAllocation = $@"
                            WITH SoldItems AS (
    
                              SELECT 
                                  od.ITEM_SKU, 
                                  SUM(ot.QTY) AS SOLD_QTY
                              FROM FAIR_MGMT.dbo.FCM_ORDER_DETAIL_ITEM AS ot
                              INNER JOIN FAIR_MGMT.dbo.FCM_ORDER_DETAIL od ON ot.ORD_DETAIL_ID = od.ORD_DETAIL_ID
                              INNER JOIN FAIR_MGMT.dbo.FCM_FILES f ON od.FILE_ID = f.FILE_ID
	                          WHERE f.FAIR_ID IN ({ids})
                              GROUP BY od.ITEM_SKU
                          ),
                          ValidConsigns AS (
     
                              SELECT *, ROW_NUMBER() OVER (PARTITION BY  MATERIAL ORDER BY CASE WHEN PLANT = '1200' THEN 1  WHEN PLANT = '1000' THEN 2 ELSE 3 END, SALES_NO) AS rn
                              FROM FCM_SALES_CONSIGN_PRINT_ITEM
                              WHERE SALES_NO IN (
                                  SELECT SALES_NO 
                                  FROM FCM_SALES_CONSIGN_PRINT_HEADER 
                                  WHERE FAIR_ID IN ({ids})
                              )
                           
                          )
                            SELECT 
                            v.MATERIAL AS ITEM_SKU,
                            v.SALES_NO,
                            v.PLANT,
                            v.STGE_LOC,
                            v.REQ_QTY
                        FROM ValidConsigns v
                        INNER JOIN SoldItems s ON s.ITEM_SKU = v.MATERIAL";

                    using (var cmd = new SqlCommand(sqlAllocation, conn))
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            allocations.Add(new Allocation
                            {
                                ITEM_SKU = reader["ITEM_SKU"].ToString(),
                                SALES_NO = reader["SALES_NO"].ToString(),
                                PLANT = reader["PLANT"].ToString(),
                                STGE_LOC = reader["STGE_LOC"].ToString(),
                                QTY = reader["REQ_QTY"] == DBNull.Value ? (float?)null : Convert.ToSingle(reader["REQ_QTY"])
                            });
                        }
                    }
                }

                

                var orderDetails = new List<dynamic>();
                using (var conn = new SqlConnection(_context.Database.GetConnectionString()))
                {
                    await conn.OpenAsync();
                    using (var cmd = conn.CreateCommand())
                    {
                        var ids = string.Join(",", fairsIds);
                        cmd.CommandText = $@"
                            SELECT 
                                ot.BOOK_NO,
                                ot.BILL_NO,
                                ot.LINE_ITEM,
                                od.BILL_DATE,
                                od.ITEM_SKU,
                                ot.QTY,
                                od.PRICE_BEF_DIS_INCVAT,
                                ot.NEW_NET_PRICE_EXCVAT,
                                t.BILL_TAX_ID,
                                f.FAIR_ID,
                                f.FAIR_STATEMENT_CODE,
                                f.CUSTID
                            FROM FAIR_MGMT.dbo.FCM_ORDER_DETAIL_ITEM AS ot
                            INNER JOIN FAIR_MGMT.dbo.FCM_ORDER_DETAIL od ON ot.ORD_DETAIL_ID = od.ORD_DETAIL_ID
                            INNER JOIN FAIR_MGMT.dbo.FCM_FILES f ON od.FILE_ID = f.FILE_ID
                            LEFT JOIN FAIR_MGMT.dbo.FCM_ORDER_TAX t ON ot.BOOK_NO = t.BOOK_NO AND ot.BILL_NO = t.BILL_NO
                            WHERE f.FAIR_ID IN ({ids})
                            ORDER BY TRY_CAST(ot.BOOK_NO AS INT), TRY_CAST(ot.BILL_NO AS INT)";
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                orderDetails.Add(new
                                {
                                    BOOK_NO = reader["BOOK_NO"].ToString(),
                                    BILL_NO = reader["BILL_NO"].ToString(),
                                    LINE_ITEM = reader["LINE_ITEM"] as int?,
                                    BILL_DATE = reader["BILL_DATE"] as DateTime?,
                                    ITEM_SKU = reader["ITEM_SKU"].ToString(),
                                    QTY = reader["QTY"] as int?,
                                    PRICE_BEF_DIS_INCVAT = reader["PRICE_BEF_DIS_INCVAT"] as decimal?,
                                    NEW_NET_PRICE_EXCVAT = reader["NEW_NET_PRICE_EXCVAT"] as decimal?,
                                    BILL_TAX_ID = reader["BILL_TAX_ID"].ToString(),
                                    CUSTID = reader["CUSTID"].ToString()
                                });
                            }
                        }
                    }
                }


                var updatedOrderDetails = new List<dynamic>();
                var errorDict = new Dictionary<string, List<float>>();
                var errorNoSaleOrder = new Dictionary<string, float>();

                foreach (var order in orderDetails)
                {
                    float remainingQty = Convert.ToSingle(order.QTY ?? 0);

                    var allocs = allocations
                        .Where(a => a.ITEM_SKU == order.ITEM_SKU )
                        .OrderBy(a => a.PLANT == "1200" ? 0 : 1)
                        .ThenBy(a => a.SALES_NO)
                        .ToList();

                    
                    foreach (var alloc in allocs.Where(a => (a.QTY ?? 0) > 0))
                    {
                        if (remainingQty <= 0) break;

                        float qtyToAssign = Math.Min(remainingQty, alloc.QTY ?? 0f);

                        updatedOrderDetails.Add(new
                        {
                            order.BOOK_NO,
                            order.BILL_NO,
                            order.LINE_ITEM,
                            order.BILL_DATE,
                            order.ITEM_SKU,
                            QTY = qtyToAssign,
                            order.PRICE_BEF_DIS_INCVAT,
                            order.NEW_NET_PRICE_EXCVAT,
                            order.BILL_TAX_ID,
                            order.CUSTID,
                            SALES_NO = alloc.SALES_NO,
                            PLANT = alloc.PLANT,
                            STGE_LOC = alloc.STGE_LOC
                        });

                        remainingQty -= qtyToAssign;
                        alloc.QTY -= qtyToAssign;
                    }

                    if (!allocs.Any())
                    {

                        string key = order.ITEM_SKU;
                        if (errorNoSaleOrder.ContainsKey(key))
                            errorNoSaleOrder[key] += remainingQty;
                        else
                            errorNoSaleOrder[key] = remainingQty;
                    }
                    else if (remainingQty > 0)
                    {
                        //ดึง sale สุดท้ายที่ตัดมาเป็น key
                        string key = $"{order.ITEM_SKU}|{allocs.LastOrDefault()?.SALES_NO ?? "Unknown"}|{allocs.LastOrDefault()?.PLANT ?? "Unknown"}|{allocs.LastOrDefault()?.STGE_LOC ?? "Unknown"}";

                        if (!errorDict.ContainsKey(key))
                            errorDict[key] = new List<float>();

                        errorDict[key].Add(remainingQty);
                    }
                }

                var errors = new List<string>();

                // SKU มี SALE_ORDER แต่ QTY ไม่พอ
                var groupedWithSale = errorDict
                 .Select(kv =>
                 {
                     var parts = kv.Key.Split('|');

                     float remainQty = kv.Value.Sum(); // จำนวนที่ขาด
                     float soldQty = orderDetails.Where(o => o.ITEM_SKU == parts[0]).Sum(o => (float)(o.QTY ?? 0)); //จำนวนขาย
                     var pickQty = soldQty - remainQty; //จำนวนที่เปิด

                     return new
                     {
                         Item = parts[0],
                         PickQty = pickQty,
                         SoldQty = soldQty,
                         RemainQty = remainQty,
                         SalesNo = parts[1],
                         Plant = parts[2],
                         StgeLoc = parts[3]

                     };
                 })
                 .ToList();


                foreach (var g in groupedWithSale)
                {
                    errors.Add($"<b>ITEM_SKU</b> : {g.Item}, <b>PICK_QTY</b> : {g.PickQty}, <b>SOLD_QTY</b> : {g.SoldQty},  <b>REMAIN</b> : {g.RemainQty}, " +
                        $" <b>SALE_ORDER</b> : {g.SalesNo},  <b>PLANT</b> : {g.Plant},  <b>STGE_LOC</b> : {g.StgeLoc}");
                }


                // SKU ไม่มี SALE_ORDER
                var groupedNoSale = errorNoSaleOrder
                    .GroupBy(kv => kv.Key.Split('|')[0])
                    .Select(g => new
                    {
                        Item = g.Key,
                        MissingQty = g.Sum(x => x.Value)
                    });

                foreach (var g in groupedNoSale)
                {
                    errors.Add($"<b>ITEM_SKU</b> : {g.Item}, <b>SOLD_QTY</b> : {g.MissingQty} <b>(ไม่พบ SALE_ORDER)</b>");
                }


                if (errors.Any())
                {
                    try
                    {
                        using (var conn = new SqlConnection(_context.Database.GetConnectionString()))
                        {
                            await conn.OpenAsync();
                            using (var transaction = conn.BeginTransaction())
                            {
                                try
                                {
                                    using (var cmd = new SqlCommand(@"
                                     DELETE FROM FCM_SALES_CONSIGN_PRINT_ITEM 
                                     WHERE SALES_NO IN (
                                         SELECT SALES_NO 
                                         FROM FCM_SALES_CONSIGN_PRINT_HEADER 
                                         WHERE FAIR_ID = @FAIR_ID
                                     )", conn, transaction))
                                    {
                                        cmd.Parameters.AddWithValue("@FAIR_ID", selectedFairId);
                                        await cmd.ExecuteNonQueryAsync();
                                    }

                                    using (var cmd = new SqlCommand(@"
                                     DELETE FROM FCM_SALES_CONSIGN_PRINT_HEADER 
                                     WHERE FAIR_ID = @FAIR_ID", conn, transaction))
                                    {
                                        cmd.Parameters.AddWithValue("@FAIR_ID", selectedFairId);
                                        await cmd.ExecuteNonQueryAsync();
                                    }

                                    await transaction.CommitAsync();
                                }
                                catch (Exception ex)
                                {
                                    await transaction.RollbackAsync();
                                    TempData["ErrorMessage"] = "ไม่สามารถลบข้อมูลได้: " + ex.Message;
                                    return RedirectToAction("Index");
                                }
                            }
                        }

                        TempData["ErrorMessage"] = string.Join("\n", errors);
                        return RedirectToAction("Index");
                    }
                    catch (Exception ex)
                    {
                        TempData["ErrorMessage"] = "เกิดข้อผิดพลาด: " + ex.Message;
                        return RedirectToAction("Index");
                    }
                }


                // Export tempfiles 
                var orderDetailsByCustomer = updatedOrderDetails.GroupBy(o => o.CUSTID);
                foreach (var custGroup in orderDetailsByCustomer)
                {
                    string custId = custGroup.Key ?? "Unknown";
                    DateTime firstBillDate = custGroup.Min(o => o.BILL_DATE) ?? DateTime.Now;
                    DateTime lastBillDate = custGroup.Max(o => o.BILL_DATE) ?? DateTime.Now;

                    string fileName = $"{custId}_{firstBillDate:yyyyMMdd}_{lastBillDate:yyyyMMdd}.txt";
                    string filePath = Path.Combine(_env.WebRootPath, "Download", fileName);

                    using (var writer = new StreamWriter(filePath, false))
                    {
                        var groupedByBookBill = custGroup.GroupBy(d => new { d.BOOK_NO, d.BILL_NO });

                        foreach (var bookBillGroup in groupedByBookBill)
                        {
                            int lineCounter = 1;
                            foreach (var detail in bookBillGroup)
                            {
                                if (lineCounter > 99) lineCounter = 1;

                                string lineNo = lineCounter.ToString("D2");
                                string billNoFormatted = detail.BILL_NO.PadLeft(4, '0');
                                string qtyFormatted = (detail.QTY ?? 0).ToString().PadLeft(9, '0');
                                decimal price = detail.NEW_NET_PRICE_EXCVAT ?? 0;
                                string priceFormatted = Math.Floor(price).ToString().PadLeft(8, '0');
                                string decFormatted1 = "0".PadLeft(4, '0');
                                string decFormatted2 = ((int)((price - Math.Floor(price)) * 100 * 1000)).ToString().PadLeft(5, '0');

                                string line = string.Join("|", new[]
                                {
                                    detail.BOOK_NO,
                                    billNoFormatted,
                                    lineNo,
                                    detail.BILL_DATE?.ToString("ddMMyyyy") ?? "",
                                    detail.PLANT ?? "",
                                    detail.STGE_LOC ?? "",
                                    detail.ITEM_SKU,
                                    qtyFormatted,
                                    decFormatted1,
                                    priceFormatted,
                                    decFormatted2,
                                    detail.SALES_NO ?? ""
                                }
                                .Concat(string.IsNullOrEmpty(detail.BILL_TAX_ID)
                                    ? Array.Empty<string>()
                                    : new[] { detail.BILL_TAX_ID }));
                                   
                                writer.WriteLine(line);
                                lineCounter++;
                            }
                        }
                    }
                }



                // export taxfiles
                var orders = new List<FairDataDTO>();
                using (var conn = new SqlConnection(_context.Database.GetConnectionString())) 
                {
                    await conn.OpenAsync();
                    using (var cmd = conn.CreateCommand())
                    {
                        var ids = string.Join(",", fairsIds);
                        cmd.CommandText = $@"
                        SELECT t.BOOK_NO, t.BILL_NO, t.BILL_DATE, t.BILL_TAX_ID,
                               t.CUSTOMER_ID_CARD, t.EMP_ID, t.TOTAL_NETAMT_INCVAT,
                               t.VAT_AMT, t.TOTAL_NETAMT_EXCVAT, t.TOTAL_QTY,
                               t.CUST_TEL, t.CUST_NAME, t.CUST_ADDR, t.CUST_POST,
                               f.FAIR_ID, f.FAIR_STATEMENT_CODE, f.CUSTID
                        FROM FCM_ORDER_TAX t
                        INNER JOIN FCM_FILES f ON t.FILE_ID = f.FILE_ID
                        WHERE FAIR_ID IN ({ids})
                        ORDER BY TRY_CAST(t.BOOK_NO AS INT), TRY_CAST(t.BILL_NO AS INT)";

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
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
                        }
                    }
                }


                var ordersByCustomer = orders.GroupBy(o => new { o.CUSTID, o.FAIR_ID });

                if (!orders.Any())
                {
                    var custIds = new List<(int FairId, string CustId)>();

                    using (var conn = new SqlConnection(_context.Database.GetConnectionString()))
                    {
                        await conn.OpenAsync();
                        using (var cmd = conn.CreateCommand())
                        {
                            var fairIdParams = fairsIds
                                .Select((id, index) => new SqlParameter($"@FairId{index}", id))
                                .ToList();

                            cmd.CommandText = $@"
                             SELECT DISTINCT FAIR_ID, CUSTID 
                             FROM FCM_FILES
                             WHERE FAIR_ID IN ({string.Join(",", fairIdParams.Select(p => p.ParameterName))})";

                            cmd.Parameters.AddRange(fairIdParams.ToArray());

                            using (var reader = await cmd.ExecuteReaderAsync())
                            {
                                while (await reader.ReadAsync())
                                {
                                    custIds.Add((
                                        reader.GetInt32(reader.GetOrdinal("FAIR_ID")),
                                        reader["CUSTID"].ToString()
                                    ));
                                }
                            }
                        }
                    }
                   
                    var tempTextDate = orderDetails
                        .GroupBy(o => o.CUSTID)
                        .ToDictionary(
                            g => g.Key,
                            g => new
                            {
                                FirstDate = g.Min(o => o.BILL_DATE) ?? DateTime.Now,
                                LastDate = g.Max(o => o.BILL_DATE) ?? DateTime.Now
                            }
                        );


                    foreach (var (fairId, custId) in custIds)
                    {
                        DateTime firstBillDate = DateTime.Now;
                        DateTime lastBillDate = DateTime.Now;

                        if (tempTextDate.TryGetValue(custId, out var dateRange))
                        {
                            firstBillDate = dateRange.FirstDate;
                            lastBillDate = dateRange.LastDate;
                        }

                        string fileName = $"{custId}_TAX_{firstBillDate:yyyyMMdd}_{lastBillDate:yyyyMMdd}.txt";
                        string filePath = Path.Combine(_env.WebRootPath, "Download", fileName);

                        using (var writer = new StreamWriter(filePath, false))
                        {
                            // ไฟล์เปล่า
                        }
                    }

                }
                else
                {
                    foreach (var custGroup in ordersByCustomer)
                    {
                        var tempTextDate = orderDetails
                       .GroupBy(o => o.CUSTID)
                       .ToDictionary(
                           g => g.Key,
                           g => new
                           {
                               FirstDate = g.Min(o => o.BILL_DATE) ?? DateTime.Now,
                               LastDate = g.Max(o => o.BILL_DATE) ?? DateTime.Now
                           }
                       );
                        string custId = string.IsNullOrEmpty(custGroup.Key.CUSTID) ? "Unknown" : custGroup.Key.CUSTID;

                        
                        DateTime firstBillDate = custGroup.Min(o => o.BILL_DATE) ?? DateTime.Now;
                        DateTime lastBillDate = custGroup.Max(o => o.BILL_DATE) ?? DateTime.Now;

                        
                        if (tempTextDate.TryGetValue(custId, out var dateRange))
                        {
                            firstBillDate = dateRange.FirstDate;
                            lastBillDate = dateRange.LastDate;
                        }

                        string fileName = $"{custId}_TAX_{firstBillDate:yyyyMMdd}_{lastBillDate:yyyyMMdd}.txt";
                        string filePath = Path.Combine(_env.WebRootPath, "Download", fileName);

                        using (var writer = new StreamWriter(filePath, false))
                        {
                            foreach (var order in custGroup)
                            {
                                string line = string.Join(",",
                                    order.BOOK_NO,
                                    order.BILL_NO,
                                    order.BILL_DATE?.ToString("yyyyMMdd") ?? "",
                                    order.BILL_TAX_ID,
                                    order.CUSTOMER_ID_CARD,
                                    order.EMP_ID,
                                    order.TOTAL_NETAMT_INCVAT,
                                    order.VAT_AMT,
                                    order.TOTAL_NETAMT_EXCVAT,
                                    order.TOTAL_QTY,
                                    order.CUST_TEL,
                                    order.CUST_NAME,
                                    order.CUST_ADDR,
                                    order.CUST_POST
                                );
                                writer.WriteLine(line);
                            }
                        }
                    }
                }

                using (var conn = new SqlConnection(_context.Database.GetConnectionString()))
                {
                    await conn.OpenAsync();
                    using (var transaction = conn.BeginTransaction())
                    {
                        try
                        {

                            using (var cmd = new SqlCommand(@"
                DELETE FROM FCM_SALES_CONSIGN_PRINT_ITEM 
                WHERE SALES_NO IN (
                    SELECT SALES_NO 
                    FROM FCM_SALES_CONSIGN_PRINT_HEADER 
                    WHERE FAIR_ID = @FAIR_ID
                )", conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@FAIR_ID", selectedFairId);
                                await cmd.ExecuteNonQueryAsync();
                            }


                            using (var cmd = new SqlCommand(@"
                DELETE FROM FCM_SALES_CONSIGN_PRINT_HEADER 
                WHERE FAIR_ID = @FAIR_ID", conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@FAIR_ID", selectedFairId);
                                await cmd.ExecuteNonQueryAsync();
                            }

                            await transaction.CommitAsync();
                        }
                        catch (Exception ex)
                        {
                            await transaction.RollbackAsync();
                            TempData["ErrorMessage"] = "ไม่สามารถลบข้อมูลได้: " + ex.Message;
                            return RedirectToAction("Index");
                        }
                    }
                }

                await _logService.SaveLog("DOWNLOAD", $"DOWNLOAD FAIRID: {selectedFairId}", "ดาวน์โหลดข้อมูลสำเร็จ", empId, url, ip);
                TempData["SaveSuccess"] = "Download Files successfully!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while saving fairStatementCode (FairCode: {FairCode})", selectedFairId);
                TempData["ErrorMessage"] =  ex.Message;
            }

            return RedirectToAction("Index");
        }


    }
}
