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
                    .OrderByDescending(f => f.FAIR_END_DATE)
                    .ToList();

            
                var statementDict = _dbcontext.MasFair
                    .Where(c => c.FLAG_STATUS == "A")
                    .ToDictionary(
                        c => c.FAIR_CODE.Trim().ToLower(),
                        c => c.FAIR_NAME
                    );

              
                var fairs = fairDataList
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
                                : f.FAIR_STATEMENT_CODE ?? "-"
                        };
                    })
                    .OrderByDescending(f => f.Text)
                    .ToList();

                UploadFairData response = new UploadFairData
                {
                    selectFairItems = fairs
                };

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
                                           && uploadFile.STEP_ID == 20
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

        public ActionResult SelectFairStatementCode(int fairId, string fairStatementCode,string startDate = null, string endDate = null)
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
                                               && uploadFile.STEP_ID == 20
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
                           && f.FAIR_STATEMENT_CODE == fairStatementCode
                           && f.STEP_ID == 20)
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

                          FAIR_DESC = $"{firstFile.FAIR_ID} - {fairDesc}"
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
        public async Task<IActionResult> Save(string SaveForm, string selectedFairId)
        {
            string empId = HttpContext.Session.GetString("EMP_ID") ?? "Unknown";
            string url = HttpContext.Request.Path;
            string ip = HttpContext.Connection.RemoteIpAddress?.ToString();

            string sap_url = "http://twcqas.wacoal.co.th:8001/sap/bc/srt/rfc/sap/Z_WS_TWC_SD_FAIR_PRINT?sap-client=500";
            string username = "TDCENTER2";
            string password = "Disp@082025";
            DataTable dt = new DataTable();

            string errorMsg = string.Empty;
            string dataLoad = _loadDataServices.GetDataFairPrint(sap_url, username, password, dt, ref errorMsg);
            if (string.IsNullOrEmpty(errorMsg))
            {
                //do something here
            }
            try
            {
                if (string.IsNullOrEmpty(selectedFairId))
                {
                    TempData["ErrorMessage"] = "กรุณาเลือก Customer ก่อน!";
                    return RedirectToAction("Index");
                }

              
                var fairsIds = selectedFairId.Split(',')
                                            .Select(c => c.Trim())
                                            .Where(c => int.TryParse(c, out _))
                                            .Select(int.Parse)
                                            .ToList();

                if (!fairsIds.Any())
                {
                    TempData["ErrorMessage"] = "ไม่มี Customer ID ที่ถูกต้อง!";
                    return RedirectToAction("Index");
                }

                var orders = new List<FairDataDTO>();

               
                using (var conn = _context.Database.GetDbConnection())
                {
                    await conn.OpenAsync();
                    using (var cmd = conn.CreateCommand())
                    {
                       
                        var ids = string.Join(",", fairsIds);
                        cmd.CommandText = $@"
                    SELECT 
                        t.BOOK_NO, t.BILL_NO, t.BILL_DATE, t.BILL_TAX_ID,
                        t.CUSTOMER_ID_CARD, t.EMP_ID, t.TOTAL_NETAMT_INCVAT,
                        t.VAT_AMT, t.TOTAL_NETAMT_EXCVAT, t.TOTAL_QTY,
                        t.CUST_TEL, t.CUST_NAME, t.CUST_ADDR, t.CUST_POST,
                        f.FAIR_ID, f.FAIR_STATEMENT_CODE,f.CUSTID
                    FROM FCM_ORDER_TAX t
                    INNER JOIN FCM_FILES f ON t.FILE_ID = f.FILE_ID
                    WHERE FAIR_ID IN ({ids})
                    ORDER BY f.FAIR_ID, t.BILL_DATE
                ";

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
                                    CUSTID = reader["CUSTID"].ToString(),
                                    
                                });
                            }
                        }
                    }
                }
 
                var ordersByCustomer = orders.GroupBy(o => o.CUSTID);

                foreach (var custGroup in ordersByCustomer)
                {
                    string custId = custGroup.Key ?? "Unknown";
                    string fileName = $"{custId}_TAX_{DateTime.Now:yyyyMMdd}.txt";
                    string filePath = Path.Combine(_env.WebRootPath, "Uploads", fileName);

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
    
                await _logService.SaveLog("DOWNLOAD", $"DOWNLOAD FAIRID: {selectedFairId}", "ดาวน์โหลดข้อมูลสำเร็จ", empId, url, ip);
                TempData["SaveSuccess"] = "Download Files successfully!";
            }
            catch (Exception ex)
            {
                Console.WriteLine("เกิดข้อผิดพลาด: " + ex.Message);
                TempData["ErrorMessage"] = "เกิดข้อผิดพลาดระหว่างบันทึกข้อมูล!";
            }

            return RedirectToAction("Index");
        }

    }
}
