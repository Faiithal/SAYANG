using Microsoft.AspNetCore.Mvc;
using SAYANG.Web.Models;
using System.Diagnostics;

namespace SAYANG.Web.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            if(User.Identity?.IsAuthenticated == true)
            {
                // Redirect to appropriate dashboard based on user role
                if (User.IsInRole("Buyer"))
                {
                    return RedirectToAction("Dashboard", "Buyer");
                }
                else if (User.IsInRole("Store"))
                {
                    return RedirectToAction("Dashboard", "Store");
                }
            }
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        public IActionResult OurMission()
        {
            return View();
        }

        public IActionResult HelpCentre()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        // Wrong-role access lands here and looks like a missing page
        public IActionResult CannotBeFound()
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            ViewData["ErrorMessage"] = "This page cannot be found.";
            return View("Error", new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
