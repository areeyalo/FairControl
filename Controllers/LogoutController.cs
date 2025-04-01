using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;

public class LogoutController : Controller
{
    public IActionResult Index()
    {
       
        HttpContext.Session.Clear();

       
        string origin = HttpContext.Session.GetString("origin");

        if (!string.IsNullOrEmpty(origin))
        {
         
            return Content("<script>window.close();</script>", "text/html");
        }
        else
        {
          
            return RedirectToAction("Login", "Login");
        }
    }
}
