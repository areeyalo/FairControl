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
using Newtonsoft.Json.Linq;


namespace FairControlManagement.Controllers
{
    public class LoginController : Controller
    {

        private readonly IWebHostEnvironment _env;
        private readonly ILogger<LoginController> _logger;
        private readonly fairdatabaseContext _context;
        private readonly AuthenServices _authenService;
        private readonly IHttpClientFactory _httpClientFactory;
    
        public LoginController(ILogger<LoginController> logger, fairdatabaseContext context,
                           IWebHostEnvironment env, AuthenServices authenService, IHttpClientFactory httpClientFactory) 
        {
            _env = env;
            _logger = logger;
            _context = context;
            _authenService = authenService;
            _httpClientFactory = httpClientFactory;
        }
      
        public IActionResult Login()
        {


            return View();

        }
        //public async Task<IActionResult> Login(string origin, string empid, string emp_id, string login_id)
        //{
        //    string empIdSession = CheckSession(empid, emp_id, login_id, null);

        //    if (!string.IsNullOrEmpty(empIdSession))
        //    {
        //        bool validUser = CheckValidUser(empIdSession, out string errorMsg);
        //        if (validUser)
        //        {
                   
        //            return await AuthByEmpId(empIdSession, origin); 
        //        }
        //        else
        //        {
        //            ViewBag.ErrorMessage = errorMsg;
        //        }
        //    }

        //    return View();
        //}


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

                    var response = client.GetAsync(DefaultConfigData.webUrl).Result;  

                    if (!response.IsSuccessStatusCode)
                    {
                        globalErrMsg = "เกิดข้อผิดพลาดขณะร้องขอข้อมูล";
                        ViewData["ErrorMessage"] = globalErrMsg;
                        return View("Index");
                    }

                    string responseString = response.Content.ReadAsStringAsync().Result; 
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
                                var userProfile = new UserName
                                {
                                    EMP_ID = jData["uid"]?.ToString(),
                                    EMP_NAME = jData["empNameTh"]?.ToString(),
                                    EMP_SURNAME = jData["empSurnameTh"]?.ToString(),
                                 
                                };

                                await _authenService.SaveLogsUserLoginAsync(userProfile.EMP_ID, userProfile.EMP_NAME, userProfile.EMP_SURNAME);
                                return Redirect("https://localhost:5283/Index/Import");

                            }
                        }
                        else
                        {
                            globalErrMsg = "ชื่อผู้ใช้หรือรหัสผ่านไม่ถูกต้อง";
                            ViewData["ErrorMessage"] = globalErrMsg;
                            return View("Login");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                globalErrMsg = ex.Message;
                ViewData["ErrorMessage"] = globalErrMsg;
                return View("Login");
            }

            return View("Login");
        }
        //public async Task<IActionResult> CheckRedirectPage(string empId)
        //{
        //    string msgErr = string.Empty;
        //    UserProfileSessionModels userRole = new UserProfileSessionModels();

        //    // Call GetUsernameRoleAsync from AuthenService
        //    var dtRole = await _authenService.GetUsernameRoleAsync(empId);  // Asynchronously fetch role data

        //    if (dtRole.Rows.Count > 0)
        //    {
        //        if (dtRole.Rows.Count == 1)
        //        {
        //            string roleName = dtRole.Rows[0]["ROLE"].ToString().Trim();

        //            // Get first page link by role name
        //            string firstPageLink = await _authenService.FindFirstPageLinkByRoleNameAsync(empId, roleName);

        //            if (!string.IsNullOrEmpty(firstPageLink))
        //            {
        //                userRole.RoleName = roleName;
        //                userRole.OnSet();

        //                string redirectLink = string.Format("~/{0}", firstPageLink);
        //                return Redirect(redirectLink);
        //            }
        //            else
        //            {
        //                msgErr = "ไม่พบหน้าเว็บสำหรับเข้าใช้งาน กรุณาตรวจสอบ";
        //            }
        //        }
        //        else
        //        {
        //            return RedirectToAction("Index", "Import");
        //        }
        //    }
        //    else
        //    {
        //        msgErr = "ไม่พบ Role ในการเข้าใช้งาน กรุณาติดต่อแอดมิน #423";
        //    }

        //    // Send back error message if we couldn't find the role
        //    ViewBag.ErrorMessage = msgErr;
        //    return View("Error");  // Or any other view you want to show
        //}


        public async Task<IActionResult> AuthByEmpId(string empId, string origin)
        {
            string globalErrMsg = string.Empty;
            JObject json;

            try
            {
                var client = _httpClientFactory.CreateClient();
                string requestUrl = DefaultConfigData.webUrl + "?username=" + empId;




                var response = await client.GetAsync(requestUrl); 

                if (response.IsSuccessStatusCode)
                {
                    
                    var responseString = await response.Content.ReadAsStringAsync();
                    string decoderesponseString = System.Text.RegularExpressions.Regex.Unescape(responseString);

                    var jsonResponse = JsonSerializer.Deserialize<JsonElement>(decoderesponseString);

                    var error = jsonResponse.GetProperty("error").GetString();
                    var status = jsonResponse.GetProperty("status").GetString();

                    if (!string.IsNullOrEmpty(error))
                    {
                        globalErrMsg += error;
                    }
                    else
                    {
                        var data = jsonResponse.GetProperty("data");
                        var uid = data.GetProperty("uid").GetString();
                        var nameTh = data.GetProperty("empNameTh").GetString();
                        var surnameTh = data.GetProperty("empSurnameTh").GetString();

                       
                        var userProfile = new UsersName
                        {
                            EMP_ID = uid,
                            EMP_NAME = nameTh,
                            EMP_SURNAME = surnameTh
                            
                        };





                        var dtRole = await _authenService.GetUsernameRoleAsync(uid);
                      


                    }
                }
                else
                {
                    globalErrMsg += "Error in response from LDAP.";
                }
            }
            catch (Exception ex)
            {
                globalErrMsg += ex.Message;
            }

            ViewBag.ErrorMessage = globalErrMsg;
            return View("Index");  
        }
    }
}
