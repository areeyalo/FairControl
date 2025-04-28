using FairControlManagement.DTO;
using System.Data;
using FairControlManagement.Models;
using FairControlManagement.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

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

        public async Task<IActionResult> Index()
        {
            string warningMessage = "";
            bool showUploadButton = true;
            string empId = HttpContext.Session.GetString("EMP_ID");
            if (string.IsNullOrEmpty(empId))
            {
                return RedirectToAction("Index", "Login");
            }

            var dtRole = await _authenService.GetUsernameRoleAsync(empId);
            if (dtRole == null || dtRole.Rows.Count == 0)
            {
                warningMessage = "ไม่พบ Role ในการเข้าใช้งาน กรุณาติดต่อแอดมิน #423";
                showUploadButton = false;

                ViewBag.WarningMessage = warningMessage;
                ViewBag.ShowUploadButton = showUploadButton;
            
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
            string empId = HttpContext.Session.GetString("EMP_ID");

            
            var dtRole = await _authenService.GetUsernameRoleAsync(empId);
            List<UserRole> roles = new List<UserRole>();

            if (dtRole != null && dtRole.Rows.Count > 0)
            {
                foreach (DataRow row in dtRole.Rows)
                {
                    roles.Add(new UserRole
                    {
                        ID = Convert.ToInt32(row["ROLE_ID"]),
                        ROLE = row["ROLE"].ToString().Trim()
                    });
                }
            }

            ViewBag.Roles = roles; 

            if (roleId <= 0)
            {
                HttpContext.Session.Remove("SelectedRole");
                HttpContext.Session.Remove("SelectedRoleName");
                ViewBag.WarningMessage = "กรุณาเลือกสิทธิ์การใช้งาน";
             
                return View("Index");
            }

            var selectedRole = roles.FirstOrDefault(r => r.ID == roleId);
            if (selectedRole != null)
            {
                HttpContext.Session.SetString("SelectedRole", roleId.ToString());
                HttpContext.Session.SetString("SelectedRoleName", selectedRole.ROLE); 
            }


            string firstPageLink = await _roleEntitiesServices.FindFirstPageLinkByRoleIdAsync(roleId);
            if (string.IsNullOrEmpty(firstPageLink))
            {
                ViewBag.WarningMessage = "ไม่พบหน้าเว็บสำหรับเข้าใช้งาน กรุณาเลือกสิทธิ์อื่น";
                return View("Index");
            }

            return Redirect($"~/{firstPageLink}");
        }



    }
}
