using System.Data;
using System.Text;
using FairControlManagement.DTO;
using FairControlManagement.Models;
using FairControlManagement.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;

namespace FairControlManagement.Controllers
{
    public class LoginController : Controller
    {
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<LoginController> _logger;
        private readonly fairdatabaseContext _context;
        private readonly AuthenServices _authenService;
        private readonly RoleEntitiesServices _roleEntitiesServices;
        private readonly IHttpClientFactory _httpClientFactory;
        public LoginController(ILogger<LoginController> logger, fairdatabaseContext context,
                           IWebHostEnvironment env, AuthenServices authenService, IHttpClientFactory httpClientFactory, RoleEntitiesServices roleEntitiesService)
        {
            _env = env;
            _logger = logger;
            _context = context;
            _authenService = authenService;
            _httpClientFactory = httpClientFactory;
            _roleEntitiesServices = roleEntitiesService;
        }

        public async Task<IActionResult> Index(string empid, string emp_id, string login_id)
        {
            string empIdSession = CheckSession(empid, emp_id, login_id);

            if (!string.IsNullOrEmpty(empIdSession))
            {
                string globalErrMsg;
                bool validUser = CheckValidUser(empIdSession, out globalErrMsg);

                if (validUser)
                {
                    return await AuthByEmpId(empIdSession);
                }
                else
                {
                    ViewBag.ErrorMessage = globalErrMsg;
                }
            }

            return View();
        }

        private bool CheckValidUser(string empId, out string errorMsg)
        {
            errorMsg = string.Empty;
            string errMsg = string.Empty;

            UserName userName = _authenService.FindUsername(empId, ref errMsg);

            if (userName == null || userName.FLAG_DEL == "1")
            {
                errorMsg = "คุณไม่มีสิทธิ์เข้าใช้งานในระบบ กรุณาขอเพิ่มสิทธิ์ผ่าน Memo Workflow (หากมีข้อสงสัยกรุณาติดต่อเบอร์ 423)";
                return false;
            }

            return true;
        }


        public string CheckSession(string empid, string emp_id, string login_id)
        {
            if (!string.IsNullOrEmpty(empid)) return empid;
            if (!string.IsNullOrEmpty(emp_id)) return emp_id;
            if (!string.IsNullOrEmpty(login_id)) return login_id;

            return null;
        }

        [HttpPost]
        public async Task<IActionResult> btnSubmitForm_Click(string username, string password)
        {
            string globalErrMsg = string.Empty;

            try
            {
                using (var client = _httpClientFactory.CreateClient())
                {
                    string encoded = Convert.ToBase64String(Encoding.GetEncoding("ISO-8859-1").GetBytes(username + ":" + password));
                    client.DefaultRequestHeaders.Add("Authorization", "Basic " + encoded);

                    string warningMessage = "";
                    bool showUploadButton = true;

                    var response = await client.GetAsync(DefaultConfigData.webUrl);

                    if (!response.IsSuccessStatusCode)
                    {
                        globalErrMsg = "เกิดข้อผิดพลาดขณะร้องขอข้อมูล";
                        ViewBag.WarningMessage = globalErrMsg;
                        return View();
                    }

                    string responseString = await response.Content.ReadAsStringAsync();
                    string decodedResponse = System.Text.RegularExpressions.Regex.Unescape(responseString);
                    var json = JObject.Parse(decodedResponse);

                    string error = json["error"]?.ToString() ?? "";
                    string status = json["status"]?.ToString() ?? "";

                    if (!string.IsNullOrEmpty(error))
                    {
                        globalErrMsg += error;
                    }
                    else
                    {
                        bool validUser = CheckValidUser(username, out globalErrMsg);

                        if (validUser)
                        {
                            var jData = json["data"] as JObject;
                            if (jData != null)
                            {
                                var empId = jData["cn"]?.ToString();
                                var empName = jData["msDS-PhoneticFirstName"]?.ToString();
                                var empSurname = jData["msDS-PhoneticLastName"]?.ToString();

                                var userProfile = new UserName
                                {
                                    EMP_ID = empId,
                                    EMP_NAME = empName,
                                    EMP_SURNAME = empSurname
                                };

                                HttpContext.Session.SetString("UserProfile", JsonConvert.SerializeObject(userProfile));

                                await _authenService.SaveLogsUserLoginAsync(userProfile.EMP_ID, userProfile.EMP_NAME, userProfile.EMP_SURNAME);

                                return RedirectToAction("CheckRedirectPage", new { empId = userProfile.EMP_ID });
                            }
                        }

                    }
                }
            }
            catch (Exception ex)
            {
                globalErrMsg = ex.Message;
                ViewBag.WarningMessage = globalErrMsg;
                return View("Index");
            }
            globalErrMsg = "ชื่อผู้ใช้หรือรหัสผ่านไม่ถูกต้อง";
            ViewBag.WarningMessage = globalErrMsg;
            return View("Index");

        }
        public async Task<IActionResult> AuthByEmpId(string empId)
        {
            string globalErrMsg = string.Empty;
            JObject json;

            try
            {
                using (var client = _httpClientFactory.CreateClient())
                {
                    var requestUrl = $"{DefaultConfigData.webLdapUrl}?username={empId}";
                    var response = await client.GetAsync(requestUrl);

                    if (!response.IsSuccessStatusCode)
                    {
                        globalErrMsg = "เกิดข้อผิดพลาดขณะร้องขอข้อมูล";
                        ViewBag.WarningMessage = globalErrMsg;
                        return View("Index");
                    }

                    string responseString = await response.Content.ReadAsStringAsync();
                    string decodedResponse = System.Text.RegularExpressions.Regex.Unescape(responseString);
                    json = JObject.Parse(decodedResponse);

                    string error = json["error"]?.ToString() ?? "";
                    if (!string.IsNullOrEmpty(error))
                    {
                        globalErrMsg += error;
                        ViewBag.WarningMessage = globalErrMsg;
                        return View("Index");
                    }

                    JObject jData = JObject.Parse(json["data"]?.ToString() ?? "{}");

                    var userProfile = new UserName
                    {
                        EMP_ID = jData["cn"]?.ToString(),
                        EMP_NAME = jData["msDS-PhoneticFirstName"]?.ToString(),
                        EMP_SURNAME = jData["msDS-PhoneticLastName"]?.ToString()
                    };

                    HttpContext.Session.SetString("UserProfile", JsonConvert.SerializeObject(userProfile));

                    await _authenService.SaveLogsUserLoginAsync(userProfile.EMP_ID, userProfile.EMP_NAME, userProfile.EMP_SURNAME);

                    return RedirectToAction("CheckRedirectPage", new { empId = userProfile.EMP_ID });
                }
            }
            catch (Exception ex)
            {
                globalErrMsg = "ชื่อผู้ใช้หรือรหัสผ่านไม่ถูกต้อง";
                ViewBag.WarningMessage = globalErrMsg;
                return View("Index");
            }
         
        

        }


        public async Task<IActionResult> CheckRedirectPage(string empId)
        {
            string warningMessage = "";
            bool showUploadButton = true;
            List<int> userRoleIds = new List<int>();

            var dtRole = await _authenService.GetUsernameRoleAsync(empId);

            if (dtRole == null || dtRole.Rows.Count == 0)
            {
                warningMessage = "ไม่พบ Role ในการเข้าใช้งาน กรุณาติดต่อแอดมิน #423";
                showUploadButton = false;

                ViewBag.WarningMessage = warningMessage;
                ViewBag.ShowUploadButton = showUploadButton;
                return View("Index");
            }
            else
            {
                foreach (DataRow row in dtRole.Rows)
                {
                    int roleId = Convert.ToInt32(row["ROLE_ID"]);
                    userRoleIds.Add(roleId);
                }

                HttpContext.Session.SetString("EMP_ID", empId);
                HttpContext.Session.SetString("Roles", JsonConvert.SerializeObject(userRoleIds));

                if (userRoleIds.Count == 1)
                {
                    string pageLink = await _roleEntitiesServices.FindFirstPageLinkByRoleIdAsync(userRoleIds[0]);
                    Console.WriteLine($"RoleId: {userRoleIds[0]}, PageLink: '{pageLink}'");

                    if (!string.IsNullOrEmpty(pageLink))
                    {
                        if (!pageLink.StartsWith("http"))
                        {
                            string baseUrl = $"{Request.Scheme}://{Request.Host}/";
                            pageLink = $"{baseUrl}{pageLink}";
                        }
                        return Redirect(pageLink);
                    }
                }
                else
                {
                    return RedirectToAction("Index","Role");
                }
            }

            ViewBag.WarningMessage = warningMessage;
            ViewBag.ShowUploadButton = showUploadButton;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> authByEmpId(string empId)
        {
            string globalErrMsg = string.Empty;
            JObject json;

            try
            {
                using (var client = _httpClientFactory.CreateClient())
                {
                    var requestUrl = $"{DefaultConfigData.webLdapUrl}?username={empId}";
                    var response = await client.GetAsync(requestUrl);


                    string warningMessage = "";
                    bool showUploadButton = true;

                   

                    if (!response.IsSuccessStatusCode)
                    {
                        globalErrMsg = "เกิดข้อผิดพลาดขณะร้องขอข้อมูล";
                        ViewBag.WarningMessage = globalErrMsg;
                        return View();
                    }

                    string responseString = await response.Content.ReadAsStringAsync();
                    string decodedResponse = System.Text.RegularExpressions.Regex.Unescape(responseString);
                    json = JObject.Parse(decodedResponse);

                    string error = json["error"]?.ToString() ?? "";
                    string status = json["status"]?.ToString() ?? "";

                    if (!string.IsNullOrEmpty(error))
                    {
                        globalErrMsg += error;
                    }
                    else
                    {

                        JObject jData = JObject.Parse(json["data"]?.ToString() ?? "{}");
                        if (jData != null)
                        {
                            var userProfile = new UserName
                            {
                                EMP_ID = jData["cn"]?.ToString(),
                                EMP_NAME = jData["msDS-PhoneticFirstName"]?.ToString(),
                                EMP_SURNAME = jData["msDS-PhoneticLastName"]?.ToString()


                                };

                            HttpContext.Session.SetString("UserProfile", JsonConvert.SerializeObject(userProfile));

                            await _authenService.SaveLogsUserLoginAsync(userProfile.EMP_ID, userProfile.EMP_NAME, userProfile.EMP_SURNAME);

                            return RedirectToAction("CheckRedirectPage", new { empId = userProfile.EMP_ID });
                        }

                    }
                    
                }
            }
            catch (Exception ex)
            {
                globalErrMsg = ex.Message;
                ViewBag.WarningMessage = globalErrMsg;
                return View("Index");
            }
            globalErrMsg = "ชื่อผู้ใช้หรือรหัสผ่านไม่ถูกต้อง";
            ViewBag.WarningMessage = globalErrMsg;
            return View("Index");

        }


    }
}
