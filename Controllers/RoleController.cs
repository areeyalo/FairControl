using FairControlManagement.Services;
using System.Data;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using FairControlManagement.Models;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Http;
using FairControlManagement.DTO;

namespace FairControlManagement.Controllers
{
    public class RoleController : Controller
    {
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<LoginController> _logger;
        private readonly fairdatabaseContext _context;
        private readonly AuthenServices _authenService;
        private readonly RoleEntitiesServices _roleEntitiesServices;
        private readonly IHttpClientFactory _httpClientFactory;

        public RoleController(ILogger<LoginController> logger, fairdatabaseContext context,
                          IWebHostEnvironment env, AuthenServices authenService, IHttpClientFactory httpClientFactory, RoleEntitiesServices roleEntitiesService)
        {
            _env = env;
            _logger = logger;
            _context = context;
            _authenService = authenService;
            _httpClientFactory = httpClientFactory;
            _roleEntitiesServices = roleEntitiesService;
        }

        public async Task<IActionResult> Role()
        {
            string empId = HttpContext.Session.GetString("EMP_ID");
            if (string.IsNullOrEmpty(empId))
            {
                return RedirectToAction("Login", "Login");
            }

            var dtRole = await _authenService.GetUsernameRoleAsync(empId);
            if (dtRole == null || dtRole.Rows.Count == 0)
            {
                ViewBag.WarningMessage = "ไม่พบ Role ในการเข้าใช้งาน กรุณาติดต่อแอดมิน #423";
                ViewBag.ShowUploadButton = false;
                return View("Login");
            }

            List<UserRole> roles = new List<UserRole>();
            foreach (DataRow row in dtRole.Rows)
            {
                roles.Add(new UserRole
                {
                    ID = Convert.ToInt32(row["ROLE_ID"]),
                    ROLE = row["ROLE"].ToString().Trim()
                });
            }

            ViewBag.Roles = roles; 
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> SelectRole(int roleId)
        {
            if (roleId <= 0)
            {
                ViewBag.WarningMessage = "กรุณาเลือกสิทธิ์การใช้งาน";
                return View("Role");
            }

          
            HttpContext.Session.SetString("SelectedRole", roleId.ToString());

           
            string firstPageLink = await _roleEntitiesServices.FindFirstPageLinkByRoleIdAsync(roleId);

            if (string.IsNullOrEmpty(firstPageLink))
            {
                ViewBag.WarningMessage = "ไม่พบหน้าเว็บสำหรับเข้าใช้งาน กรุณาตรวจสอบ";
                return View("Role");
            }

            return Redirect($"/{firstPageLink}");
        }





    }
}
