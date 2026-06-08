using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SmartAttendance.Web.Models;

namespace SmartAttendance.Web.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;

    public HomeController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    public IActionResult Index()
    {
        int port = HttpContext.Request.Host.Port ?? HttpContext.Connection.LocalPort;
        if (User.Identity?.IsAuthenticated == true)
        {
            if (port == 5001 && User.IsInRole(SmartAttendance.Core.Entities.UserRoles.Admin))
                return RedirectToAction("Dashboard", "Admin");
            if (port == 5002 && User.IsInRole(SmartAttendance.Core.Entities.UserRoles.Teacher))
                return RedirectToAction("Dashboard", "Teacher");
            if (port == 5003 && User.IsInRole(SmartAttendance.Core.Entities.UserRoles.Student))
                return RedirectToAction("Dashboard", "Student");
        }

        if (port == 5001 || port == 5002 || port == 5003)
        {
            return RedirectToAction("Login", "Account");
        }

        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
