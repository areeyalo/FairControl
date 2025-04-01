using FairControlManagement.Services;
using System.Data;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using FairControlManagement.Models;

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
        public IActionResult Role()
        {
            return View();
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
    }
}
