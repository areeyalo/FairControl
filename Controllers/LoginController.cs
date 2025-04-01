using System.Data;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using FairControlManagement.DTO;
using FairControlManagement.Models;
using FairControlManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.Web.CodeGenerators.Mvc.Templates.BlazorIdentity.Pages.Manage;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using static System.Runtime.InteropServices.JavaScript.JSType;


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
                           IWebHostEnvironment env, AuthenServices authenService,IHttpClientFactory httpClientFactory, RoleEntitiesServices roleEntitiesService) 
        {
            _env = env;
            _logger = logger;
            _context = context;
            _authenService = authenService;
            _httpClientFactory = httpClientFactory;
            _roleEntitiesServices = roleEntitiesService;
        }
      
        public IActionResult Login()
        {

            return View();

        }
      
        private bool CheckValidUser(string empId, out string errorMsg)
        {
            errorMsg = string.Empty;

           
            string errMsg = string.Empty;

            UserName userName = _authenService.FindUsername(empId, ref errMsg);

            if (userName == null)
            {
                errorMsg = "คุณไม่มีสิทธิ์เข้าใช้งานในระบบ กรุณาขอเพิ่มสิทธิ์ผ่าน Memo Workflow (หากมีข้อสงสัยกรุณาติดต่อเบอร์ 423)";
                return false;
            }


            if (userName.FLAG_DEL == "1")  
            {
                errorMsg = "คุณไม่มีสิทธิ์เข้าใช้งานในระบบ กรุณาขอเพิ่มสิทธิ์ผ่าน Memo Workflow (หากมีข้อสงสัยกรุณาติดต่อเบอร์ 423)";
                return false;
            }


            return true;
        }

        public string CheckSession(string empid, string emp_id, string login_id, string empidSession)
        {

            string empIdReturn = null;

            if (!string.IsNullOrEmpty(empid)) { empIdReturn = empid; }
            if (!string.IsNullOrEmpty(emp_id)) { empIdReturn = emp_id; }
            if (!string.IsNullOrEmpty(login_id)) { empIdReturn = login_id; }
            if (!string.IsNullOrEmpty(empidSession)) { empIdReturn = empidSession; }

            return empIdReturn;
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
                        return View("Login");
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
                return View("Login");
            }
            globalErrMsg = "ชื่อผู้ใช้หรือรหัสผ่านไม่ถูกต้อง";
            ViewBag.WarningMessage = globalErrMsg;
            return View("Login");
          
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
                return View("Login");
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

                bool redirected = false;

                foreach (int roleId in userRoleIds)
                {
                    string pageLink = await _roleEntitiesServices.FindFirstPageLinkByRoleIdAsync(roleId);
                    Console.WriteLine($"RoleId: {roleId}, PageLink: '{pageLink}'");

                    if (!string.IsNullOrEmpty(pageLink))
                    {
                      
                        if (!pageLink.StartsWith("http"))
                        {
                            string baseUrl = $"{Request.Scheme}://{Request.Host}/"; 
                            pageLink = $"{baseUrl}{pageLink}"; 
                        }

                        redirected = true;
                        return Redirect(pageLink);
                    }
                }


            }


            ViewBag.WarningMessage = warningMessage;
            ViewBag.ShowUploadButton = showUploadButton;
            return View();
        }








        //public async Task<IActionResult> AuthByEmpId(string empId, string origin)
        //{
        //    string globalErrMsg = string.Empty;
        //    JObject json;

        //    try
        //    {
        //        var client = _httpClientFactory.CreateClient();
        //        string requestUrl = DefaultConfigData.webUrl + "?username=" + empId;




        //        var response = await client.GetAsync(requestUrl); 

        //        if (response.IsSuccessStatusCode)
        //        {

        //            var responseString = await response.Content.ReadAsStringAsync();
        //            string decoderesponseString = System.Text.RegularExpressions.Regex.Unescape(responseString);

        //            var jsonResponse = JsonSerializer.Deserialize<JsonElement>(decoderesponseString);

        //            var error = jsonResponse.GetProperty("error").GetString();
        //            var status = jsonResponse.GetProperty("status").GetString();

        //            if (!string.IsNullOrEmpty(error))
        //            {
        //                globalErrMsg += error;
        //            }
        //            else
        //            {
        //                var data = jsonResponse.GetProperty("data");
        //                var uid = data.GetProperty("uid").GetString();
        //                var nameTh = data.GetProperty("empNameTh").GetString();
        //                var surnameTh = data.GetProperty("empSurnameTh").GetString();


        //                var userProfile = new UsersName
        //                {
        //                    EMP_ID = uid,
        //                    EMP_NAME = nameTh,
        //                    EMP_SURNAME = surnameTh

        //                };





        //                var dtRole = await _authenService.GetUsernameRoleAsync(uid);



        //            }
        //        }
        //        else
        //        {
        //            globalErrMsg += "Error in response from LDAP.";
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        globalErrMsg += ex.Message;
        //    }

        //    ViewBag.ErrorMessage = globalErrMsg;
        //    return View("Index");  
        //}
    }
}
