using System.Data;
using System.Globalization;
using System.Text;
using FairControlManagement.DTO;
using FairControlManagement.Models;
using FairControlManagement.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using ClosedXML.Excel;
using HtmlAgilityPack;
using System.Text;
using Microsoft.AspNetCore.Mvc;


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
            if (string.IsNullOrEmpty(selectedRole) || !(selectedRole == "1" || selectedRole == "9"))
            {
                HttpContext.Session.Remove("SelectedRole");
                HttpContext.Session.Remove("SelectedRoleName");
                return RedirectToAction("Index", "Role");
            }

            string rolesJson = HttpContext.Session.GetString("Roles");
            List<int> roleIds = rolesJson != null ? JsonConvert.DeserializeObject<List<int>>(rolesJson) : new List<int>();

            if (roleIds.Contains(1) || roleIds.Contains(2))
            {

                DateTime startDate = DateTime.Now.AddDays(-1);
                DateTime endDate = DateTime.Now;

                var fairUploads = (
                      from f in _context.ImportTotalFile
                      join u in _context.UploadsFile on f.FILE_ID equals u.FILE_ID
                      where f.BILL_DATE >= startDate && f.BILL_DATE <= endDate
                            && u.FLAG_DEL == "0"
                      select new { f.BILL_DATE, u.FAIR_STATEMENT_CODE }
                  ).ToList(); 

                var masFairs = _dbcontext.MasFair
                    .Where(m => m.FLAG_STATUS == "A")
                    .ToList();


                var fairs = (from fu in fairUploads
                             join m in masFairs on fu.FAIR_STATEMENT_CODE.ToLower().Trim() equals m.FAIR_CODE.ToLower().Trim()
                             orderby fu.FAIR_STATEMENT_CODE descending
                             select new
                             {
                                 fu.FAIR_STATEMENT_CODE,
                                 m.FAIR_NAME
                             })
             .GroupBy(x => x.FAIR_STATEMENT_CODE)
             .Select(g => g.First())
             .Select(x => new SelectListItem
             {
                 Value = x.FAIR_STATEMENT_CODE,
                 Text = x.FAIR_STATEMENT_CODE + " - " + x.FAIR_NAME
             })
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

        public IActionResult Search(DateTime? startDate = null, DateTime? endDate = null, string fairStatementCode = "")
        {
            
            var fairDataWithDates = (from import in _context.ImportTotalFile
                                     join upload in _context.UploadsFile
                                     on import.FILE_ID equals upload.FILE_ID
                                     where upload.FLAG_DEL == "0"
                                     select new
                                     {
                                         upload.FAIR_STATEMENT_CODE,
                                         upload.BILL_DATE
                                     })
                                     .ToList();


            if (startDate.HasValue)
            {
                fairDataWithDates = fairDataWithDates
                    .Where(f => f.BILL_DATE >= startDate.Value)
                    .ToList();
            }

            if (endDate.HasValue)
            {
                fairDataWithDates = fairDataWithDates
                    .Where(f => f.BILL_DATE <= endDate.Value)
                    .ToList();
            }

            var masFairs = _dbcontext.MasFair
         .Where(m => m.FLAG_STATUS == "A")
         .ToList();

            var fairs = (from f in fairDataWithDates
                         join m in masFairs
                         on (f.FAIR_STATEMENT_CODE ?? "").Trim().ToLower()
                            equals (m.FAIR_CODE ?? "").Trim().ToLower()
                         select new
                         {
                             f.FAIR_STATEMENT_CODE,
                             m.FAIR_NAME,
                             f.BILL_DATE
                         })
              .GroupBy(x => x.FAIR_STATEMENT_CODE)  
              .Select(g => g.OrderBy(x => x.BILL_DATE).First()) 
              .OrderByDescending(x => x.FAIR_STATEMENT_CODE)
              .Select(x => new SelectListItem
              {
                  Value = x.FAIR_STATEMENT_CODE ?? "-",
                  Text = $"{x.FAIR_STATEMENT_CODE} - {x.FAIR_NAME ?? "-"}"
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

        public async Task<ActionResult> SelectFairStatementCode(int fairId, string fairStatementCode, string startDate = null, string endDate = null)
        {
            try
            {
                DateTime start = DateTime.TryParseExact(startDate, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var startParsed)
                          ? startParsed
                          : DateTime.Now.AddDays(-1);

                DateTime end = DateTime.TryParseExact(endDate, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var endParsed)
                               ? endParsed
                               : DateTime.Now;


                var fairDataWithDates = (from upload in _context.UploadsFile
                                         join fair in _context.FairData
                                         on upload.FAIR_ID equals fair.FAIR_ID
                                         where upload.FLAG_DEL == "0"
                                               && upload.BILL_DATE.HasValue
                                               && upload.BILL_DATE.Value.Date >= start.Date
                                               && upload.BILL_DATE.Value.Date <= end.Date
                                         select new
                                         {
                                             fair.FAIR_STATEMENT_CODE,
                                             upload.BILL_DATE
                                         })
                                .ToList();

              
                var masFairs = _dbcontext.MasFair
                    .Where(c => c.FLAG_STATUS == "A")
                    .ToDictionary(c => c.FAIR_CODE.Trim().ToLower(), c => c.FAIR_NAME);


                var fairs = fairDataWithDates
                .GroupBy(f => f.FAIR_STATEMENT_CODE)
                .Select(g => g.OrderBy(f => f.BILL_DATE).First()) 
                .OrderByDescending(f => f.FAIR_STATEMENT_CODE)
                .Select(f =>
                {
                    var key = (f.FAIR_STATEMENT_CODE ?? "").Trim().ToLower();
                    string fairName = masFairs.ContainsKey(key) ? masFairs[key] ?? "-" : "-";

                    return new SelectListItem
                    {
                        Value = f.FAIR_STATEMENT_CODE ?? "-",
                        Text = $"{f.FAIR_STATEMENT_CODE} - {fairName}"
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


                var fairDataTable = (from upload in _context.UploadsFile
                                     join import in _context.ImportTotalFile
                                     on upload.FILE_ID equals import.FILE_ID
                                     where upload.FLAG_DEL == "0"
                                           && upload.FAIR_STATEMENT_CODE == fairStatementCode
                                           && import.BILL_DATE.HasValue
                                           && import.BILL_DATE.Value.Date >= start.Date
                                           && import.BILL_DATE.Value.Date <= end.Date
                                     select new
                                     {
                                         upload,
                                         import.BILL_DATE
                                     })

                              .ToList()
                              .GroupBy(x => new { x.upload.FAIR_ID, x.BILL_DATE })
                              .Select(group =>
                              {
                                  var firstFile = group.First().upload;
                                  if (firstFile == null) return null;

                                  var codeKey = (firstFile.FAIR_STATEMENT_CODE ?? "").Trim().ToLower();
                                  var fairName = masFairs.ContainsKey(codeKey) ? masFairs[codeKey] : string.Empty;

                                  var cust = customers.FirstOrDefault(c => c.CUST_ID == firstFile.CUSTID);

                                  var fairDesc = fairDescDict.ContainsKey(firstFile.FAIR_ID ?? 0)
                                                 ? fairDescDict[firstFile.FAIR_ID ?? 0]
                                                 : "-";

                                  var bookNoStep10 = string.Join(",", group.Where(f => f.upload.STEP_ID == 10)
                                                                           .Select(f => f.upload.BOOK_NO)
                                                                           .Distinct());
                                  var bookNoStep20 = string.Join(",", group.Where(f => f.upload.STEP_ID == 20)
                                                                           .Select(f => f.upload.BOOK_NO)
                                                                           .Distinct());


                                  int downloadCount = 0;
                                  var downloadLogsList = new List<DownloadLog>();

                                  if (firstFile.FAIR_ID.HasValue)
                                  {
                                      var logs = _context.Logs
                                          .Where(l => l.LOG_ACTION == "DOWNLOAD" && l.LOG_DETAIL.Contains("DOWNLOAD FAIR ID :"))
                                          .Select(l => new { l.LOG_DETAIL, l.CREATED_BY, l.CREATED_ON })
                                          .ToList();

                                      var username = _context.UsersName
                                     .Select(u => new { u.EMP_ID, u.EMP_NAME, u.EMP_SURNAME })
                                     .ToDictionary(u => u.EMP_ID, u => new { u.EMP_NAME, u.EMP_SURNAME });


                                      foreach (var log in logs)
                                      {
                                          var match = System.Text.RegularExpressions.Regex.Match(log.LOG_DETAIL, @"DOWNLOAD FAIR ID\s*:\s*(\d+)");
                                          if (!match.Success) continue;

                                          int fairIdInLog = int.Parse(match.Groups[1].Value);
                                          if (fairIdInLog != firstFile.FAIR_ID) continue;

                                          int detailIndex = log.LOG_DETAIL.IndexOf("DETAIL:");
                                          if (detailIndex < 0) continue;

                                          string jsonPart = log.LOG_DETAIL.Substring(detailIndex + "DETAIL:".Length).Trim();
                                          try
                                          {
                                              var details = System.Text.Json.JsonSerializer.Deserialize<List<DownloadDetail>>(jsonPart);
                                              if (details == null) continue;

                                              var count = details.Count(d =>
                                                  DateTime.TryParse(d.BILL_DATE, out var billDate)
                                                  && group.Key.BILL_DATE.HasValue
                                                  && billDate.Date == group.Key.BILL_DATE.Value.Date
                                              );

                                              if (count > 0)
                                              {
                                                  downloadCount += count;

                                                  string empName = username.TryGetValue(log.CREATED_BY, out var user)? user.EMP_NAME: "";
                                                  string empSurname = username.TryGetValue(log.CREATED_BY, out user)? user.EMP_SURNAME: "";

                                                  downloadLogsList.Add(new DownloadLog
                                                  {
                                                      CREATED_BY = log.CREATED_BY,
                                                      CREATED_ON = log.CREATED_ON,
                                                      EMP_NAME = empName,
                                                      EMP_SURNAME = empSurname
                                                  });
                                                  

                                              }
                                          }
                                          catch { continue; }
                                      }
                                  }


                                  return new FairDataDTO
                                  {
                                      FAIR_ID = firstFile.FAIR_ID ?? 0,
                                      FAIR_STATEMENT_CODE = string.IsNullOrEmpty(firstFile.FAIR_STATEMENT_CODE)
                                          ? fairName
                                          : string.IsNullOrEmpty(fairName)
                                          ? firstFile.FAIR_STATEMENT_CODE
                                          : $"{firstFile.FAIR_STATEMENT_CODE} - {fairName}",
                                      CUSTID = cust != null
                                          ? $"{firstFile.CUSTID} - {cust.CUST_NAME}"
                                          : (firstFile.CUSTID ?? string.Empty),
                                      CUSTNO = cust != null
                                          ? $"{firstFile.CUSTID}"
                                          : (firstFile.CUSTID ?? string.Empty),
                                      FAIR_DESC = $"{firstFile.FAIR_ID} - {fairDesc}",
                                      BOOK_NO_STEP10 = string.IsNullOrEmpty(bookNoStep10) ? "-" : bookNoStep10,
                                      BOOK_NO_STEP20 = string.IsNullOrEmpty(bookNoStep20) ? "-" : bookNoStep20,
                                      BILL_DATE = group.Key.BILL_DATE,
                                      DOWNLOADCOUNT = downloadCount,
                                      DOWNLOAD_LOGS = downloadLogsList
                                    

                                  };
                              })
                              .Where(f => f != null)
                              .OrderBy(f => f.BILL_DATE)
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
        public async Task<IActionResult> DownloadFiles(string SaveForm, string[] selectedFairId)
        {
            string empId = HttpContext.Session.GetString("EMP_ID") ?? "Unknown";
            string url = HttpContext.Request.Path;
            string ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            string sap_url = "http://twcdev.wacoal.co.th:8000/sap/bc/srt/rfc/sap/Z_WS_TWC_SD_FAIR_PRINT?sap-client=500";
            string username = "twcpgm";
            string password = "Pgm@102025";
            string errorMsg = string.Empty;

            try
            {
                var selectedList = new List<(int FairId, string BookNo)>();

                foreach (var item in selectedFairId)
                {
                    if (string.IsNullOrWhiteSpace(item)) continue;

                    var parts = item.Split('|', StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length < 2) continue;

                    foreach (var segment in item.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        var subParts = segment.Split('|');
                        if (subParts.Length == 2 && int.TryParse(subParts[0], out int fairId))
                        {
                            selectedList.Add((fairId, subParts[1].Trim()));
                        }
                        else if (int.TryParse(parts[0], out int fairId2))
                        {
                            selectedList.Add((fairId2, segment.Trim()));
                        }
                    }
                }

                var fairsIds = selectedList.Select(x => x.FairId).Distinct().ToList();
                var selectedBooks = selectedList.Select(x => x.BookNo).Distinct().ToList();


                //หา SaleConsign ที่เปิดไว้
                var salesConsignNos = new List<string>();
                List<SaleConsign> listSaleConsign = new List<SaleConsign>();
                using (var conn = _context.Database.GetDbConnection())
                {
                    await conn.OpenAsync();
                    using (var cmd = conn.CreateCommand())
                    {

                        var listFairids = new List<string>();
                        for (int i = 0; i < fairsIds.Count; i++)
                        {
                            string paramName = "@FairId" + i;
                            listFairids.Add(paramName);

                            var p = cmd.CreateParameter();
                            p.ParameterName = paramName;
                            p.Value = fairsIds[i];
                            p.DbType = System.Data.DbType.Int32;
                            cmd.Parameters.Add(p);
                        }

                        cmd.CommandText = $@"
                        SELECT sc.SALES_CONSIGN_NO, convert(varchar, sc.CREATE_ON, 23) AS SALES_DATE, sc.SOLD_TO,sch.SALES_ORG,sch.DISTR_CHAN,sch.DIVISION,f.FAIR_START_DATE
                        FROM SHEET_SALES_HEADER as sh
                        INNER JOIN FAIR as f ON sh.FAIR_ID = f.FAIR_ID
                        INNER JOIN FAIR_POINT as p ON sh.POINT_ID = p.POINT_ID AND sh.FAIR_ID = p.FAIR_ID
                        INNER JOIN SALES_CONSIGN_HEADER as sc ON sh.HEAD_ID = sc.HEAD_ID
                        LEFT JOIN SALES_CONSIGN_PRINT_HEADER as sch ON sc.SALES_CONSIGN_NO = sch.SALES_NO
                        WHERE sh.FAIR_ID IN ({string.Join(",", listFairids)})
                          AND p.POINT_STATUS != 'D'
                          AND sh.SHEET_STATUS != 'D'
                        GROUP BY sc.SALES_CONSIGN_NO,sc.CREATE_ON,sc.SOLD_TO,sch.SALES_ORG,sch.DISTR_CHAN,sch.DIVISION,f.FAIR_START_DATE
                        ORDER BY sc.CREATE_ON ASC";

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

               // Call Webservices
                var fairPrintData = _loadDataServices.GetDataFairPrint(
    sap_url, username, password, salesConsignNos, listSaleConsign, ref errorMsg);

                if (fairPrintData == null || fairPrintData.OrderHeaders == null || !fairPrintData.OrderHeaders.Any() || fairPrintData.OrderItems == null || !fairPrintData.OrderItems.Any())
                {
                    TempData["ErrorMessage"] = "ไม่พบข้อมูลจาก BAPI";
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
                                 TOT_REQ_QTY, TOT_NET_VALUE, TOT_VAT_VALUE, MMTYPE, MOV_PR, CREATE_ON, CREATE_BY, FAIR_ID, TOT_DLV_QTY, FAIR_NAME, TOT_ISSUE_QTY, TOT_BAL_QTY, TOT_PICKUP_QTY)
                                VALUES 
                                (@SALES_NO, @DELIVERY_NO, @SALES_ORG, @DISTR_CHAN, @DIVISION, @SOLD_TO, @PO_NUMBER, @DOC_DATE,
                                 @TOT_REQ_QTY, @TOT_NET_VALUE, @TOT_VAT_VALUE, @MMTYPE, @MOV_PR, @CREATE_ON, @CREATE_BY , @FAIR_ID, @TOT_DLV_QTY, @FAIR_NAME, @TOT_ISSUE_QTY, @TOT_BAL_QTY, @TOT_PICKUP_QTY)";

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
                                 MMTYPE, MOV_PR, PLANT, SHIP_POINT, STGE_LOC, DLV_QTY, 
                                 SALES_UNIT, BASE_UOM, PROFIT_CTR, ACCT_ASSGT, CREATED_BY, BUILDING, FLOOR, 
                                 RETAIL_PRICE, RETAIL_PRICE_INCVAT, NETPRICE_INCVAT, MATERIAL_GROUP, STPRS, PICK_LOC, ISSUE_QTY, PICKUP_QTY, BAL_QTY, PRD_BUS, PRD_BUS_DESC)
                                VALUES
                                (@SALES_NO, @SALES_ITEM, @DELIVERY_NO, @MATERIAL, @REQ_QTY, @NET_PRICE, @NET_VALUE, @VAT_VALUE,
                                 @MMTYPE, @MOV_PR, @PLANT, @SHIP_POINT, @STGE_LOC, @DLV_QTY,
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

                //รายการ remain ที่ให้ allocate ตาม ITEM_SKU
                var consignMatches = new List<Allocation>();
                var orderDetails = new List<OrderDetailDTO>();

                using (var conn = new SqlConnection(_context.Database.GetConnectionString()))
                {
                    await conn.OpenAsync();

                    var bookParams = string.Join(",", selectedBooks.Select((b, i) => $"@Book{i}"));
                    var fairParams = string.Join(",", fairsIds.Select((f, i) => $"@Fair{i}"));

                    string sqlAllocation = $@"
                    WITH SoldItems AS (
                        SELECT 
                            od.ITEM_SKU, 
                            SUM(ot.QTY) AS SOLD_QTY
                        FROM FCM_ORDER_DETAIL_ITEM AS ot
                        INNER JOIN FCM_ORDER_DETAIL AS od ON ot.ORD_DETAIL_ID = od.ORD_DETAIL_ID
                        INNER JOIN FCM_FILES AS f ON od.FILE_ID = f.FILE_ID
                        WHERE ot.BOOK_NO IN ({bookParams})
                          AND f.FLAG_DEL != '1' AND od.FLAG_DEL != '1'
                        GROUP BY od.ITEM_SKU
                    ),
                    ValidConsigns AS (
                        SELECT *, ROW_NUMBER() OVER (PARTITION BY MATERIAL ORDER BY 
                            CASE WHEN PLANT = '1200' THEN 1  
                                 WHEN PLANT = '1000' THEN 2 
                                 ELSE 3 END, SALES_NO) AS rn
                        FROM FCM_SALES_CONSIGN_PRINT_ITEM
                        WHERE SALES_NO IN (
                            SELECT SALES_NO 
                            FROM FCM_SALES_CONSIGN_PRINT_HEADER 
                            WHERE FAIR_ID IN ({fairParams})
                        )
                    )
                    SELECT 
                        v.MATERIAL AS ITEM_SKU,
                        v.SALES_NO,
                        v.PLANT,
                        v.STGE_LOC,
                        v.SALES_ITEM,
                        v.BAL_QTY
                    FROM ValidConsigns v
                    INNER JOIN SoldItems s ON s.ITEM_SKU = v.MATERIAL";


                    using (var cmd = new SqlCommand(sqlAllocation, conn))
                    {
                        for (int i = 0; i < selectedBooks.Count; i++)
                        {
                            cmd.Parameters.AddWithValue($"@Book{i}", selectedBooks[i]);
                        }

                        for (int i = 0; i < fairsIds.Count; i++)
                        {
                            cmd.Parameters.AddWithValue($"@Fair{i}", fairsIds[i]);
                        }

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                consignMatches.Add(new Allocation
                                {
                                    ITEM_SKU = reader["ITEM_SKU"].ToString(),
                                    SALES_NO = reader["SALES_NO"].ToString(),
                                    PLANT = reader["PLANT"].ToString(),
                                    STGE_LOC = reader["STGE_LOC"].ToString(),
                                    SALES_ITEM = reader["SALES_ITEM"] != DBNull.Value ? Convert.ToInt32(reader["SALES_ITEM"]) : 0,
                                    QTY = reader["BAL_QTY"] == DBNull.Value ? (float?)null : Convert.ToSingle(reader["BAL_QTY"])
                                });
                            }
                        }
                    }

                    //order ที่ต้อง allocate
                    string sqlOrderDetails = $@"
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
                            TRY_CAST(ot.BILL_NO AS INT);
                        ";


                    using (var cmd = new SqlCommand(sqlOrderDetails, conn))
                    {
                        for (int i = 0; i < selectedBooks.Count; i++)
                        {
                            cmd.Parameters.AddWithValue($"@Book{i}", selectedBooks[i]);
                        }

                        for (int i = 0; i < fairsIds.Count; i++)
                        {
                            cmd.Parameters.AddWithValue($"@Fair{i}", fairsIds[i]);
                        }


                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                orderDetails.Add(new OrderDetailDTO
                                {
                                    BOOK_NO = reader["BOOK_NO"].ToString(),
                                    BILL_NO = reader["BILL_NO"].ToString(),
                                    LINE_ITEM = reader["LINE_ITEM"] as int?,
                                    BILL_DATE = reader["BILL_DATE"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["BILL_DATE"]),
                                    ITEM_SKU = reader["ITEM_SKU"].ToString(),
                                    QTY = reader["QTY"] as int?,
                                    NEW_NET_PRICE_EXCVAT = reader["NEW_NET_PRICE_EXCVAT"] as decimal?,
                                    BILL_TAX_ID = reader["BILL_TAX_ID"].ToString(),
                                    CUSTID = reader["CUSTID"].ToString(),
                                    FAIR_STATEMENT_CODE = reader["FAIR_STATEMENT_CODE"].ToString(),
                                    NET_PRICE_INCVAT = reader["NET_PRICE_INCVAT"] as decimal?,
                                });
                            }
                        }
                    }
                }

               //  กำหนดลำดับ allocate 
                var allocDict = consignMatches
                 .GroupBy(a => a.ITEM_SKU)
                 .ToDictionary(
                     g => g.Key,
                     g => g.OrderBy(a => a.PLANT == "1200" ? 0 : 1)
                           .ThenBy(a => a.SALES_NO)
                           .ToList()
                 );

                var updatedOrderDetails = new List<dynamic>();
                var errorDict = new Dictionary<string, List<float>>();
                var errorNoSaleOrder = new Dictionary<string, float>();

                //orderDetails จับคู่กับ consignMatches ตาม SKU
                foreach (var order in orderDetails)
                {
                    float requireQty = Convert.ToSingle(order.QTY ?? 0);

                    if (!allocDict.TryGetValue(order.ITEM_SKU, out var allocs) || !allocs.Any())
                    {

                        string key = order.ITEM_SKU;
                        if (errorNoSaleOrder.ContainsKey(key))
                            errorNoSaleOrder[key] += requireQty;
                        else
                            errorNoSaleOrder[key] = requireQty;
                        continue;
                    }

                    foreach (var alloc in allocs.Where(a => (a.QTY ?? 0) > 0))
                    {
                        if (requireQty <= 0) break;
                        float qtyToAssign = Math.Min(requireQty, alloc.QTY ?? 0f);

                        updatedOrderDetails.Add(new
                        {
                            order.BOOK_NO,
                            order.BILL_NO,
                            order.LINE_ITEM,
                            order.BILL_DATE,
                            order.ITEM_SKU,
                            QTY = qtyToAssign,
                            order.NEW_NET_PRICE_EXCVAT,
                            order.BILL_TAX_ID,
                            order.CUSTID,
                            order.FAIR_STATEMENT_CODE,
                            order.NET_PRICE_INCVAT,
                            SALES_ITEM = alloc.SALES_ITEM,
                            SALES_NO = alloc.SALES_NO,
                            PLANT = alloc.PLANT,
                            STGE_LOC = alloc.STGE_LOC
                        });

                        requireQty -= qtyToAssign;  // ลดจำนวน orderdetail(ขายจริง)
                        alloc.QTY -= qtyToAssign;   // ลดจำนวน remain (คงเหลือ)
                    } 

                    if (requireQty > 0)
                    {
                        var lastAlloc = allocs.LastOrDefault();
                        string key = $"{order.ITEM_SKU}|{lastAlloc?.SALES_NO ?? "Unknown"}|{(lastAlloc?.SALES_ITEM != null ? lastAlloc.SALES_ITEM.ToString() : "Unknown")}|{lastAlloc?.PLANT ?? "Unknown"}|{lastAlloc?.STGE_LOC ?? "Unknown"}";


                        if (!errorDict.ContainsKey(key))
                            errorDict[key] = new List<float>();

                        errorDict[key].Add(requireQty);
                    }
                }


                // SKU Shortage
                var errors = new List<string>();
                var groupedWithSale = errorDict
                 .Select(kv =>
                 {
                     var parts = kv.Key.Split('|');
                     float requireQty = kv.Value.Sum(); // จำนวน Qty shortage
                     float soldQty = orderDetails.Where(o => o.ITEM_SKU == parts[0]).Sum(o => (float)(o.QTY ?? 0)); //จำนวน Qty ขาย
                     var pickQty = soldQty - requireQty; //จำนวน Qty คงเหลือ

                     return new
                     {
                         Item = parts[0],
                         PickQty = pickQty,
                         SoldQty = soldQty,
                         RequireQty = requireQty,
                         SalesNo = parts[1],
                         SalesItem = parts[2],
                         Plant = parts[3],
                         StgeLoc = parts[4]
                        

                     };
                 })
                 .ToList();

                foreach (var g in groupedWithSale)
                {
                    errors.Add($"<b>ITEM_SKU</b> : {g.Item}, <b>SOLD_QTY</b> : {g.SoldQty}, <b>PICK_QTY</b> : {g.PickQty},  <b>REMAIN</b> : {g.RequireQty}, " +
                        $" <b>SALE_ORDER</b> : {g.SalesNo},<b>SALE_ITEM</b> : {g.SalesItem},  <b>PLANT</b> : {g.Plant},  <b>STGE_LOC</b> : {g.StgeLoc}");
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

                                    var ids = string.Join(",", fairsIds);


                                    using (var cmd = new SqlCommand($@"
                DELETE FROM FCM_SALES_CONSIGN_PRINT_ITEM 
                WHERE SALES_NO IN (
                    SELECT SALES_NO 
                    FROM FCM_SALES_CONSIGN_PRINT_HEADER 
                    WHERE FAIR_ID IN ({ids})
                )", conn, transaction))
                                    {
                                        await cmd.ExecuteNonQueryAsync();
                                    }


                                    using (var cmd = new SqlCommand($@"
                DELETE FROM FCM_SALES_CONSIGN_PRINT_HEADER 
                WHERE FAIR_ID IN ({ids})", conn, transaction))
                                    {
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

                        // groupedWithSale
                        var tb = new System.Text.StringBuilder();
                        if (groupedWithSale.Any())
                        {
                            tb.Append("<h5>Material Shortage</h5>");
                            tb.Append("<table class='table table-bordered table-striped'>");
                            tb.Append("<thead class='table-danger'><tr>");
                            tb.Append("<th>Material</th><th>Sold_Qty</th><th>Remain_Qty</th><th style='color:red'>Shortage</th><th>SaleOrder</th><th>Sales_Item</th><th>Plant</th><th>Stge_Loc</th>");
                            tb.Append("</tr></thead><tbody>");

                            foreach (var g in groupedWithSale)
                            {
                                tb.Append("<tr>");
                                tb.Append($"<td>{g.Item}</td>");
                                tb.Append($"<td>{g.SoldQty}</td>");
                                tb.Append($"<td>{g.PickQty}</td>");
                                tb.Append($"<td style='color:red'>{g.RequireQty}</td>");
                                tb.Append($"<td>{g.SalesNo}</td>");
                                tb.Append($"<td>{g.SalesItem}</td>");
                                tb.Append($"<td>{g.Plant}</td>");
                                tb.Append($"<td>{g.StgeLoc}</td>");
                                tb.Append("</tr>");
                            }
                            tb.Append("</tbody></table>");
                        }

                        // groupedNoSale
                        if (groupedNoSale.Any())
                        {
                            tb.Append("<h5>ไม่พบ Material ที่เปิด Sales Order </h5>");
                            tb.Append("<table class='table table-bordered table-striped'>");
                            tb.Append("<thead class='table-danger'><tr>");
                            tb.Append("<th>Material</th><th>Sold_Qty</th>");
                            tb.Append("</tr></thead><tbody>");

                            foreach (var g in groupedNoSale)
                            {
                                tb.Append("<tr>");
                                tb.Append($"<td>{g.Item}</td>");
                                tb.Append($"<td>{g.MissingQty}</td>");
                                tb.Append("</tr>");
                            }
                            tb.Append("</tbody></table>");
                        }

                        TempData["ErrorTable"] = tb.ToString();
                        TempData["FairStatementCode"] = orderDetails.FirstOrDefault()?.FAIR_STATEMENT_CODE ?? "FAIR";

                        return RedirectToAction("Index");
                    }
                    catch (Exception ex)
                    {
                        TempData["ErrorMessage"] = "เกิดข้อผิดพลาด: " + ex.Message;
                        return RedirectToAction("Index");
                    }
                }

                // Export tempfiles 
                var orderDetailsByCustomer = updatedOrderDetails.GroupBy(o => new { o.CUSTID, BillDate = o.BILL_DATE?.Date });
                var generatedFilePathsTemp = new List<GeneratedFile>();

                foreach (var custBillGroup in orderDetailsByCustomer)
                {
                    string custId = custBillGroup.Key.CUSTID ?? "UnknownCust";
                    DateTime billDate = custBillGroup.Key.BillDate ?? DateTime.Now;
                    DateTime lastBillDate = custBillGroup.Key.BillDate ?? DateTime.Now;
                    string fileName = $"{custId}_{billDate:yyyyMMdd}_{lastBillDate:yyyyMMdd}.txt";

                    var memoryStream = new MemoryStream();
                    using (var writer = new StreamWriter(memoryStream, new UTF8Encoding(false), 1024, true))
                    {
                        
                        writer.WriteLine("BOOK|BILL|LN|BILL_DATE|PLANT|STLG|MAT-ID|QTY|PRICE|SALES_ORDER|FTAX_ID|SALES_ITEMNO");

                        var groupedByBookBill = custBillGroup.GroupBy(d => new { d.BOOK_NO, d.BILL_NO });

                        foreach (var bookBillGroup in groupedByBookBill)
                        {
                            int lineCounter = 1;
                            foreach (var detail in bookBillGroup)
                            {
                                if (lineCounter > 99) lineCounter = 1;
                                string lineNo = lineCounter.ToString("D2");
                                string billNoFormatted = detail.BILL_NO.PadLeft(4, '0');
                                decimal qtyValue = Convert.ToDecimal(detail.QTY ?? 0f);
                                decimal priceValue = Convert.ToDecimal(detail.NEW_NET_PRICE_EXCVAT ?? 0f);
                                string qtyFormatted = qtyValue.ToString("000000000.0000");
                                string priceFormatted = priceValue.ToString("00000000000.00");
                                string salesItemFormatted = detail.SALES_ITEM.ToString("D6");


                                string line = string.Join("|", new[]
                                    {
                                    detail.BOOK_NO,
                                    billNoFormatted,
                                    lineNo,
                                    detail.BILL_DATE?.ToString("yyyyMMdd") ?? "",
                                    detail.PLANT ?? "",
                                    detail.STGE_LOC ?? "",
                                    detail.ITEM_SKU,
                                    qtyFormatted,
                                    priceFormatted,
                                    detail.SALES_NO ?? "",
                                    detail.BILL_TAX_ID ?? "",
                                    salesItemFormatted
                                });

                                writer.WriteLine(line);
                                lineCounter++;

                            }
                        }
                    }

                    memoryStream.Position = 0;
                    generatedFilePathsTemp.Add(new GeneratedFile { FileName = fileName, Stream = memoryStream });
                }

               // รายการ tax
                var orders = new List<FairDataDTO>();

                using (var conn = new SqlConnection(_context.Database.GetConnectionString()))
                {
                    await conn.OpenAsync();
                    using (var cmd = conn.CreateCommand())
                    {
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
                        {
                            cmd.Parameters.AddWithValue($"@Book{i}", selectedBooks[i]);
                        }

                        for (int i = 0; i < fairsIds.Count; i++)
                        {
                            cmd.Parameters.AddWithValue($"@Fair{i}", fairsIds[i]);
                        }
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

                // Export taxfiles 
                var ordersByCustomerBillDate = orders
     .Where(o => o.BILL_DATE.HasValue)
     .GroupBy(o => new { o.CUSTID, BillDate = o.BILL_DATE.Value.Date });
                var generatedFilePathsTax = new List<GeneratedFile>();

              
                    var custIds = new List<string>();
                    using (var conn = new SqlConnection(_context.Database.GetConnectionString()))
                    {
                        await conn.OpenAsync();
                        using (var cmd = conn.CreateCommand())
                        {
                            var fairIdParams = fairsIds
                                .Select((id, index) => new SqlParameter($"@FairId{index}", id))
                                .ToList();

                            cmd.CommandText = $@"
                            SELECT DISTINCT CUSTID 
                            FROM FCM_FILES
                            WHERE FAIR_ID IN ({string.Join(",", fairIdParams.Select(p => p.ParameterName))})";

                            cmd.Parameters.AddRange(fairIdParams.ToArray());

                            using (var reader = await cmd.ExecuteReaderAsync())
                            {
                                while (await reader.ReadAsync())
                                    custIds.Add(reader["CUSTID"].ToString());
                            }
                        }
                    }

                 //มีข้อมูล 
                if (orders.Any())
                {
                   
                    var ordersByCustBookDate = orders
                        .Where(o => o.BILL_DATE.HasValue)
                        .GroupBy(o => new { o.CUSTID,BillDate = o.BILL_DATE.Value.Date });

                
                    foreach (var group in ordersByCustBookDate)
                    {
                        string custId = string.IsNullOrEmpty(group.Key.CUSTID) ? "Unknown" : group.Key.CUSTID;
                        DateTime billDate = group.Key.BillDate;

                        string fileName = $"{custId}_TAX_{billDate:yyyyMMdd}_{billDate:yyyyMMdd}.txt";
                        var memoryStream = new MemoryStream();

                        using (var writer = new StreamWriter(memoryStream, new UTF8Encoding(false), 1024, true))
                        {
                            writer.WriteLine("BOOK|BILL|BILL_DATE|TAXINV|IDENT_ID|BRANCH_NO|TOTAMT_INCVAT|VAT|TOTAMT_EXCVAT|QTY|TEL|NAME|ADDRESS|POSTCODE");

                            foreach (var order in group)
                            {
                                string line = string.Join("|",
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

                        memoryStream.Position = 0;
                        generatedFilePathsTax.Add(new GeneratedFile { FileName = fileName, Stream = memoryStream });
                    }
                }

              //ไม่มีข้อมูล
                foreach (var fairId in fairsIds)
                {
                    foreach (var bookNo in selectedBooks)
                    {
                      
                        foreach (var custId in custIds)
                        {
                           
                            var billDateList = orderDetails
                                .Where(o => o.BILL_DATE.HasValue)
                                .Select(o => o.BILL_DATE.Value.Date)
                                .Distinct()
                                .DefaultIfEmpty(DateTime.Now)
                                .ToList();

                            foreach (var billDate in billDateList)
                            {
                                string fileName = $"{custId}_TAX_{billDate:yyyyMMdd}_{billDate:yyyyMMdd}.txt";
                                var memoryStream = new MemoryStream();

                               
                                using (var writer = new StreamWriter(memoryStream, new UTF8Encoding(false), 1024, true))
                                {
                                    // สร้างไฟล์เปล่า
                                }
                                memoryStream.Position = 0;

                                if (!generatedFilePathsTax.Any(f => f.FileName.Equals(fileName, StringComparison.OrdinalIgnoreCase)))
                                {
                                    generatedFilePathsTax.Add(new GeneratedFile
                                    {
                                        FileName = fileName,
                                        Stream = memoryStream
                                    });
                                }
                            }
                        }
                    }
                }

               
                using (var conn = new SqlConnection(_context.Database.GetConnectionString()))
                {
                    await conn.OpenAsync();
                    try
                    {
                        var ids = string.Join(",", fairsIds);


                        using (var deleteCmd = new SqlCommand($@"
        DELETE FROM FCM_SALES_CONSIGN_PRINT_ITEM 
        WHERE SALES_NO IN (
            SELECT SALES_NO 
            FROM FCM_SALES_CONSIGN_PRINT_HEADER 
            WHERE FAIR_ID IN ({ids})
        )", conn))
                        {
                            await deleteCmd.ExecuteNonQueryAsync();
                        }


                        using (var deleteCmd = new SqlCommand($@"
        DELETE FROM FCM_SALES_CONSIGN_PRINT_HEADER 
        WHERE FAIR_ID IN ({ids})", conn))
                        {
                            await deleteCmd.ExecuteNonQueryAsync();
                        }
                    }
                    catch (Exception delEx)
                    {
                        TempData["ErrorMessage"] = "ไม่สามารถลบข้อมูลได้: " + delEx.Message;
                        return RedirectToAction("Index");
                    }


                    using (var transaction = conn.BeginTransaction())
                    {
                        try
                        {

                            var fairIdParams = fairsIds.Select((f, i) => $"@Fair{i}").ToArray();
                            var bookNoParams = selectedBooks.Select((b, i) => $"@Book{i}").ToArray();

                            string fairIdIn = string.Join(",", fairIdParams);
                            string bookNoIn = string.Join(",", bookNoParams);

                                var sb = new System.Text.StringBuilder();
                                sb.Append("<table border='1' cellpadding='5' cellspacing='0' style='border-collapse:collapse;'>");
                                sb.Append("<tr style='background-color:#f2f2f2;'>");
                                sb.Append("<th>ไฟล์</th>");
                                sb.Append("<th>BOOK_NO</th>");
                                sb.Append("<th>QTY (TXT)</th>");
                                sb.Append("<th>QTY (FO)</th>");
                                sb.Append("<th>NET_PRICE_INCVAT (TXT)</th>");
                                sb.Append("<th>NET_PRICE_INCVAT (FO)</th>");
                                sb.Append("<th>Diff QTY</th>");
                                sb.Append("<th>Diff NET_PRICE_INCVAT</th>");
                                sb.Append("</tr>");

                                bool hasError = false;

                            // SUM ORDER.FO
                            var fairBookSumsOrder = new Dictionary<(int FairId, string BookNo), (decimal SumQty, decimal SumNetPriceIncvat)>();

                            using (var cmd = new SqlCommand($@"
                                        SELECT 
                                            f.FAIR_ID,
                                            od.BOOK_NO,
                                            SUM(od.TOTAL_QTY) AS SUM_QTY,
                                            SUM(od.NETPRICE_INCVAT * od.TOTAL_QTY) AS SUM_NETPRICE_INCVAT
                                        FROM FCM_ORDER_DETAIL AS od
                                        INNER JOIN FCM_FILES f ON od.FILE_ID = f.FILE_ID
                                        WHERE f.FAIR_ID IN ({fairIdIn})
                                          AND od.BOOK_NO IN ({bookNoIn})
                                          AND f.FLAG_DEL = '0' AND od.FLAG_DEL = '0'
                                          AND (od.BILL_STATUS IS NULL OR od.BILL_STATUS != 'cancelled')
                                        GROUP BY f.FAIR_ID, od.BOOK_NO
                                    ", conn, transaction))
                            {
                                for (int i = 0; i < fairsIds.Count; i++)
                                    cmd.Parameters.AddWithValue(fairIdParams[i], fairsIds[i]);

                                for (int i = 0; i < selectedBooks.Count; i++)
                                    cmd.Parameters.AddWithValue(bookNoParams[i], selectedBooks[i]);

                                using (var reader = await cmd.ExecuteReaderAsync())
                                {
                                    while (await reader.ReadAsync())
                                    {
                                        int fairId = Convert.ToInt32(reader["FAIR_ID"]);
                                        string bookNo = reader["BOOK_NO"].ToString();
                                        decimal sumQty = reader["SUM_QTY"] != DBNull.Value ? Convert.ToDecimal(reader["SUM_QTY"]) : 0;
                                        decimal sumNet = reader["SUM_NETPRICE_INCVAT"] != DBNull.Value ? Convert.ToDecimal(reader["SUM_NETPRICE_INCVAT"]) : 0;

                                        fairBookSumsOrder[(fairId, bookNo)] = (sumQty, sumNet);
                                    }
                                }
                            }

                            //SUM TEMP.TXT
                            decimal totalQtyTempAll = 0;
                            decimal totalNetPriceExcvatTempAll = 0;
                            decimal totalNetPriceIncvatTempAll = 0;
                            decimal totalVatTempAll = 0;

                            List<string> allBookNos = new List<string>();

                            foreach (var fairId in fairsIds)
                            {

                                foreach (var file in generatedFilePathsTemp)
                                {

                                    var fileBookSummary = new Dictionary<string, (decimal Qty, decimal NetExcvat)>();
                                    bool headerAdded = false;

                                    file.Stream.Position = 0;
                                    using (var reader = new StreamReader(file.Stream, Encoding.UTF8, true, 1024, true))
                                    {
                                        while (!reader.EndOfStream)
                                        {
                                            var line = reader.ReadLine();
                                            if (string.IsNullOrEmpty(line)) continue;

                                            var parts = line.Split('|');
                                            if (parts.Length < 9) continue;

                                            string bookNo = parts[0];
                                            decimal qty = decimal.TryParse(parts[7], out var q) ? q : 0;  //7
                                            decimal price = decimal.TryParse(parts[8], out var p) ? p : 0; //8

                                            if (!fileBookSummary.ContainsKey(bookNo))
                                                fileBookSummary[bookNo] = (0, 0);

                                            var current = fileBookSummary[bookNo];
                                            fileBookSummary[bookNo] = (current.Qty + qty, current.NetExcvat + (price * qty));
                                        }
                                    }


                                    foreach (var kvp in fileBookSummary)
                                    {
                                        string bookNo = kvp.Key;
                                        decimal totalQtyTempFile = kvp.Value.Qty;
                                        decimal totalVatTempFile = Math.Round(kvp.Value.NetExcvat * 0.07m, 2);
                                        decimal totalNetPriceIncvatTempFile = Math.Round(kvp.Value.NetExcvat + totalVatTempFile, 0);

                                        if (!fairBookSumsOrder.TryGetValue((fairId, bookNo), out var foSum))
                                            continue;

                                        decimal roundedQtyTxt = totalQtyTempFile;
                                        decimal roundedQtyFo = foSum.SumQty;
                                        decimal roundedNetTxt = totalNetPriceIncvatTempFile;    
                                        decimal roundedNetFo = foSum.SumNetPriceIncvat;

                                        bool qtyMismatch = roundedQtyTxt != roundedQtyFo;
                                        bool netMismatch = roundedNetTxt != roundedNetFo;

                                        if (qtyMismatch || netMismatch)
                                        {
                                            hasError = true;
                                            sb.Append("<tr>");
                                            if (!headerAdded)
                                            {
                                                sb.Append("<tr><td colspan='8' style='background-color:#ffcccc; font-weight:bold;'>TEMP.TXT</td></tr>");
                                                headerAdded = true;
                                            }
                                            sb.AppendFormat("<td>{0} </td>", file.FileName);
                                            sb.AppendFormat("<td>{0}</td>", bookNo);
                                            sb.AppendFormat("<td{0}>{1:N2}</td>", qtyMismatch ? " style='color:red;'" : "", roundedQtyTxt);
                                            sb.AppendFormat("<td{0}>{1:N2}</td>", qtyMismatch ? " style='color:red;'" : "", roundedQtyFo);
                                            sb.AppendFormat("<td{0}>{1:N0}</td>", netMismatch ? " style='color:red;'" : "", roundedNetTxt);
                                            sb.AppendFormat("<td{0}>{1:N0}</td>", netMismatch ? " style='color:red;'" : "", roundedNetFo);
                                            sb.AppendFormat("<td>{0:N2}</td>", roundedQtyTxt - roundedQtyFo);
                                            sb.AppendFormat("<td>{0:N0}</td>", roundedNetTxt - roundedNetFo);
                                            sb.Append("</tr>");
                                        }
                                    }
                                    decimal totalQtyTempFileSum = fileBookSummary.Sum(x => x.Value.Qty);
                                    decimal totalNetExcvatTempFileSum = fileBookSummary.Sum(x => x.Value.NetExcvat);
                                    decimal totalVatTempFileSum = Math.Round(totalNetExcvatTempFileSum * 0.07m, 2);
                                    decimal totalNetIncvatTempFileSum = Math.Round(totalNetExcvatTempFileSum + totalVatTempFileSum, 0);

                                    totalQtyTempAll += totalQtyTempFileSum;
                                    totalNetPriceExcvatTempAll += totalNetExcvatTempFileSum;
                                    totalNetPriceIncvatTempAll += totalNetIncvatTempFileSum;
                                    totalVatTempAll += totalVatTempFileSum;

                                    allBookNos.AddRange(fileBookSummary.Keys);
                                }
                            }
                            // SUM TAX.FO
                            var fairBookSumsTax = new Dictionary<(int FairId, string BookNo), (decimal SumQty, decimal SumNetPriceIncvat)>();

                            using (var cmd = new SqlCommand($@"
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
                                    ", conn, transaction))
                            {
                                for (int i = 0; i < fairsIds.Count; i++)
                                    cmd.Parameters.AddWithValue(fairIdParams[i], fairsIds[i]);

                                for (int i = 0; i < selectedBooks.Count; i++)
                                    cmd.Parameters.AddWithValue(bookNoParams[i], selectedBooks[i]);

                                using (var reader = await cmd.ExecuteReaderAsync())
                                {
                                    while (await reader.ReadAsync())
                                    {
                                        int fairId = Convert.ToInt32(reader["FAIR_ID"]);
                                        string bookNo = reader["BOOK_NO"].ToString();
                                        decimal sumQty = reader["SUM_QTY"] != DBNull.Value ? Convert.ToDecimal(reader["SUM_QTY"]) : 0;
                                        decimal sumNet = reader["SUM_NETPRICE_INCVAT"] != DBNull.Value ? Convert.ToDecimal(reader["SUM_NETPRICE_INCVAT"]) : 0;

                                        fairBookSumsTax[(fairId, bookNo)] = (sumQty, sumNet);
                                    }
                                }
                            }

                            //SUM TAX.TXT
                            foreach (var fairId in fairsIds)
                            {
                                foreach (var file in generatedFilePathsTax)
                                {

                                    var taxFileSums = new Dictionary<string, (decimal SumQty, decimal SumNetPriceIncvat)>();
                                    bool headerAdded = false;

                                    file.Stream.Position = 0;
                                    using (var reader = new StreamReader(file.Stream, Encoding.UTF8, true, 1024, true))
                                    {
                                        while (!reader.EndOfStream)
                                        {
                                            var line = reader.ReadLine();
                                            if (string.IsNullOrEmpty(line)) continue;

                                            var parts = line.Split(',');
                                            if (parts.Length < 10) continue;

                                            string bookNo = parts[0].Trim();
                                            decimal price = decimal.TryParse(parts[6], out var p) ? p : 0;  //6
                                            int qty = int.TryParse(parts[9], out var q) ? q : 0;  //9

                                            if (!taxFileSums.ContainsKey(bookNo))
                                                taxFileSums[bookNo] = (0, 0);

                                            taxFileSums[bookNo] = (
                                                taxFileSums[bookNo].SumQty + qty,
                                                taxFileSums[bookNo].SumNetPriceIncvat + price
                                            );

                                        }
                                    }
                                    foreach (var kv in taxFileSums)
                                    {
                                        string bookNo = kv.Key;
                                        var fileSum = kv.Value;

                                        if (!fairBookSumsTax.TryGetValue((fairId, bookNo), out var dbSum))
                                            continue;
                                       
                                        int roundedQtyTxt = (int)fileSum.SumQty;
                                        int roundedQtyFo = (int)dbSum.SumQty;
                                        decimal roundedNetTxt = fileSum.SumNetPriceIncvat;
                                        decimal roundedNetFo = dbSum.SumNetPriceIncvat;

                                        bool qtyMismatch = roundedQtyTxt != roundedQtyFo;
                                        bool netMismatch = roundedNetTxt != roundedNetFo;

                                        if (qtyMismatch || netMismatch)
                                        {
                                            hasError = true;
                                            if (!headerAdded)
                                            {
                                                sb.Append("<tr><td colspan='8' style='background-color:#ffcccc; font-weight:bold;'>TAX.TXT</td></tr>");
                                                headerAdded = true;
                                            }
                                            sb.Append("<tr>");
                                            sb.AppendFormat("<td>{0} </td>", file.FileName);
                                            sb.AppendFormat("<td>{0}</td>", bookNo);
                                            sb.AppendFormat("<td{0}>{1:N0}</td>", qtyMismatch ? " style='color:red;'" : "", roundedQtyTxt);
                                            sb.AppendFormat("<td{0}>{1:N0}</td>", qtyMismatch ? " style='color:red;'" : "", roundedQtyFo);
                                            sb.AppendFormat("<td{0}>{1:N0}</td>", netMismatch ? " style='color:red;'" : "", roundedNetTxt);
                                            sb.AppendFormat("<td{0}>{1:N0}</td>", netMismatch ? " style='color:red;'" : "", roundedNetFo);
                                            sb.AppendFormat("<td>{0:N0}</td>", roundedQtyTxt - roundedQtyFo);
                                            sb.AppendFormat("<td>{0:N0}</td>", roundedNetTxt - roundedNetFo);
                                            sb.Append("</tr>");
                                        }
                                    }
                                }
                            }
                            sb.Append("</table>");

                            if (hasError)
                            {

                                foreach (var file in generatedFilePathsTemp.Concat(generatedFilePathsTax))
                                {
                                    file.Stream?.Dispose();
                                }


                                foreach (var file in generatedFilePathsTemp.Concat(generatedFilePathsTax))
                                {
                                    if (!string.IsNullOrEmpty(file.FileName) && System.IO.File.Exists(file.FileName))
                                    {
                                        System.IO.File.Delete(file.FileName);
                                    }
                                }

                                TempData["ErrorMessage"] = sb.ToString();
                                await transaction.RollbackAsync();
                                return RedirectToAction("Index");
                            }

                            try
                            {
                                // Save to table downloadtext
                                string bookNosCombined = string.Join(",", selectedBooks);
                                string salesNos = string.Join(",", updatedOrderDetails.Select(o => o.SALES_NO).Distinct());
                                string custId = updatedOrderDetails.Select(o => o.CUSTID).FirstOrDefault() ?? "Unknown";
                                string fairCode = updatedOrderDetails.Select(o => o.FAIR_STATEMENT_CODE).FirstOrDefault() ?? "Unknown";
                                string fairIdsCombined = string.Join(",", fairsIds);
                                int headId;

                                using (var cmd = new SqlCommand(@"
                                INSERT INTO FCM_DOWNLOADTEXT_HEADER
                                (FAIR_ID, SALES_NO, BOOK_NO, TOT_QTY, TOT_NET_PRICE_EXCVAT, TOT_NET_PRICE_INCVAT, TOT_VAT, CREATED_BY, CREATE_ON, FAIR_STATEMENT_CODE, CUST_ID)
                                OUTPUT INSERTED.HEAD_ID
                                VALUES (@FAIR_ID, @SALES_NO, @BOOK_NO, @TOT_QTY, @TOT_NET_PRICE_EXCVAT, @TOT_NET_PRICE_INCVAT, @TOT_VAT, @CREATED_BY, @CREATE_ON, @FAIR_STATEMENT_CODE, @CUST_ID)",
                                    conn, transaction))
                                {
                                    cmd.Parameters.AddWithValue("@FAIR_ID", fairIdsCombined);
                                    cmd.Parameters.AddWithValue("@SALES_NO", salesNos);
                                    cmd.Parameters.AddWithValue("@BOOK_NO", bookNosCombined);
                                    cmd.Parameters.AddWithValue("@TOT_QTY", totalQtyTempAll);
                                    cmd.Parameters.AddWithValue("@TOT_NET_PRICE_EXCVAT", totalNetPriceExcvatTempAll);
                                    cmd.Parameters.AddWithValue("@TOT_NET_PRICE_INCVAT", totalNetPriceIncvatTempAll);
                                    cmd.Parameters.AddWithValue("@TOT_VAT", totalVatTempAll);
                                    cmd.Parameters.AddWithValue("@CREATED_BY", empId);
                                    cmd.Parameters.AddWithValue("@CREATE_ON", DateTime.Now);
                                    cmd.Parameters.AddWithValue("@FAIR_STATEMENT_CODE", fairCode);
                                    cmd.Parameters.AddWithValue("@CUST_ID", custId);

                                    headId = (int)await cmd.ExecuteScalarAsync();
                                }


                                foreach (var detail in updatedOrderDetails)
                                {
                                    using (var cmd = new SqlCommand(@"
                                INSERT INTO FCM_DOWNLOADTEXT_ITEM
                                (BOOK_NO, BILL_NO, LINE_ITEM, BILL_DATE, PLANT, STGE_LOC, ITEM_SKU, QTY, NET_PRICE_EXCVAT, SALES_NO, HEAD_ID)
                                VALUES (@BOOK_NO, @BILL_NO, @LINE_ITEM, @BILL_DATE, @PLANT, @STGE_LOC, @ITEM_SKU, @QTY, @NET_PRICE_EXCVAT, @SALES_NO, @HEAD_ID)",
                                        conn, transaction))
                                    {
                                        cmd.Parameters.AddWithValue("@BOOK_NO", detail.BOOK_NO ?? (object)DBNull.Value);
                                        cmd.Parameters.AddWithValue("@BILL_NO", detail.BILL_NO ?? (object)DBNull.Value);
                                        cmd.Parameters.AddWithValue("@LINE_ITEM", detail.LINE_ITEM ?? (object)DBNull.Value);
                                        cmd.Parameters.AddWithValue("@BILL_DATE", detail.BILL_DATE ?? (object)DBNull.Value);
                                        cmd.Parameters.AddWithValue("@PLANT", detail.PLANT ?? (object)DBNull.Value);
                                        cmd.Parameters.AddWithValue("@STGE_LOC", detail.STGE_LOC ?? (object)DBNull.Value);
                                        cmd.Parameters.AddWithValue("@ITEM_SKU", detail.ITEM_SKU ?? (object)DBNull.Value);
                                        cmd.Parameters.AddWithValue("@QTY", detail.QTY ?? 0);
                                        cmd.Parameters.AddWithValue("@NET_PRICE_EXCVAT", detail.NEW_NET_PRICE_EXCVAT ?? 0);
                                        cmd.Parameters.AddWithValue("@SALES_NO", detail.SALES_NO ?? (object)DBNull.Value);
                                        cmd.Parameters.AddWithValue("@HEAD_ID", headId);

                                        await cmd.ExecuteNonQueryAsync();
                                    }
                                }
                            }

                            catch (Exception ex)
                            {
                                await transaction.RollbackAsync();
                                TempData["ErrorMessage"] = "ไม่สามารถบันทึกข้อมูลได้: " + ex.Message;
                                return RedirectToAction("Index");
                            }

                            //ดาวน์โหลดไฟล์
                            var downloadFileUrls = new List<string>();
                            string exportDir = Path.Combine(_env.WebRootPath, "TempFiles");
                            Directory.CreateDirectory(exportDir);

                            foreach (var file in generatedFilePathsTemp.Concat(generatedFilePathsTax))
                            {
                                file.Stream.Position = 0;
                                string filePath = Path.Combine(exportDir, file.FileName);
                                using (var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write))
                                {
                                    await file.Stream.CopyToAsync(fileStream);
                                }

                                string fileUrl = Url.Content($"~/TempFiles/{file.FileName}");
                                downloadFileUrls.Add(fileUrl);


                                //ลบไฟล์ออกจาก server
                                _ = Task.Run(async () =>
                                {
                                    await Task.Delay(60000);
                                    if (System.IO.File.Exists(filePath))
                                        System.IO.File.Delete(filePath);
                                });
                            }

                            await transaction.CommitAsync();

                            var fairsLog = string.Join(",", selectedList.Select(x => x.FairId).Distinct());
                            var groupedByBill = updatedOrderDetails.GroupBy(o => new { BillDate = o.BILL_DATE?.Date });
                            var logDetails = new List<object>();

                            foreach (var group in groupedByBill)
                            {
                                
                                var billDate = group.Key.BillDate?.ToString("yyyy-MM-dd");
                                var bookNos = group.Select(o => o.BOOK_NO).Distinct()
                                    .Where(b => !string.IsNullOrWhiteSpace(b))
                                    .ToList();

                                logDetails.Add(new
                                {
                                    BOOKNO = bookNos,
                                    BILL_DATE = billDate
                                });
                            }

                            var logJson = System.Text.Json.JsonSerializer.Serialize(logDetails);
                            await _logService.SaveLog("DOWNLOAD",$"DOWNLOAD FAIR ID : {fairsLog} DETAIL: {logJson}","ดาวน์โหลดข้อมูลสำเร็จ",empId, url, ip);

                            TempData["DownloadFiles"] = string.Join(",", downloadFileUrls);
                            TempData["SaveSuccess"] = "Download files successfully!";

                            return RedirectToAction("Index");
                        }
                        catch (Exception ex)
                        {
                            await transaction.RollbackAsync();
                            TempData["ErrorMessage"] = "ไม่สามารถบันทึกข้อมูลได้: " + ex.Message;
                            return RedirectToAction("Index");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while saving fairStatementCode (FairCode: {FairCode})", selectedFairId);
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction("Index");
            }

        }
        [HttpPost]
        public IActionResult ExportErrorTableToExcel()
        {
            if (TempData["ErrorTable"] == null)
                return BadRequest("ไม่มีข้อมูล ErrorTable");

            string htmlTable = TempData["ErrorTable"].ToString();
            var doc = new HtmlAgilityPack.HtmlDocument();
            doc.LoadHtml(htmlTable);

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.AddWorksheet("Sheet1");
                int row = 1;

              
                var sections = doc.DocumentNode.SelectNodes("//h5");

                if (sections != null)
                {
                    foreach (var section in sections)
                    {
                      
                        worksheet.Cell(row, 1).Value = section.InnerText.Trim();
                        worksheet.Cell(row, 1).Style.Font.Bold = true;
                        worksheet.Cell(row, 1).Style.Font.FontSize = 16;
                        worksheet.Cell(row, 1).Style.Font.FontColor = XLColor.White;
                        worksheet.Cell(row, 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#e51c23");
                        worksheet.Range(row, 1, row, 5).Merge(); 
                        row += 2;

                 
                        var table = section.NextSibling;
                        while (table != null && table.Name != "table")
                            table = table.NextSibling;

                        if (table != null)
                        {
                            var headers = table.SelectNodes(".//thead/tr/th");
                            var rows = table.SelectNodes(".//tbody/tr");
                            if (headers != null)
                            {
                                for (int i = 0; i < headers.Count; i++)
                                {
                                    var cell = worksheet.Cell(row, i + 1);
                                    cell.Value = headers[i].InnerText.Trim();
                                    cell.Style.Font.Bold = true;
                                    cell.Style.Font.FontSize = 13;
                                    cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#e0e0e0");
                                    cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                                    cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                                    cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                                    cell.WorksheetColumn().Width = 20;

                         
                                    if (i == 3) 
                                    {
                                        cell.Style.Font.FontColor = XLColor.FromHtml("#e51c23");
                                    }
                                }
                                worksheet.Row(row).Height = 22;
                                row++;
                            }

                            if (rows != null)
                            {
                                foreach (var r in rows)
                                {
                                    var cells = r.SelectNodes("./td");
                                    for (int i = 0; i < cells.Count; i++)
                                    {
                                        var cell = worksheet.Cell(row, i + 1);
                                        cell.Value = cells[i].InnerText.Trim();
                                        cell.Style.Font.FontSize = 12;
                                        cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                                        cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

                                       
                                        if (i == 3)
                                        {
                                            cell.Style.Font.FontColor = XLColor.FromHtml("#e51c23");
                                        }
                                    }
                                    worksheet.Row(row).Height = 20;
                                    row++;
                                }
                            }

                            row += 2; 
                        }
                    }
                }

                worksheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    string fairCode = TempData["FairStatementCode"]?.ToString() ?? "FAIR";
                    string fileName = $"{fairCode}_{DateTime.Now:ddMMyyyy}.xlsx";

                    return File(stream.ToArray(),
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        fileName);
                }
            }
        }

    }
}
