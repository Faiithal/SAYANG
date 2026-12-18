using Microsoft.AspNetCore.Mvc;
using SAYANG.Web.Models;
using System.Diagnostics;

namespace SAYANG.Web.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
{
            var model = new HomeIndexViewModel
            {
                FeaturedListings = new List<FoodRescueItem>
                {
                    new FoodRescueItem
                    {
                        Id = 1,
                        Title = "Sizzling sisig rice meal",
                        StoreName = "Lutong Bahay Kitchen",
                        Price = 120,
                        OriginalPrice = 240,
                        DiscountPercent = 50,
                        QuantityAvailable = 3,
                        UnitLabel = "meals",
                        PickupWindow = "5:00–7:00 PM"
                    },
                    new FoodRescueItem
                    {
                        Id = 2,
                        Title = "Freshly baked pastry box",
                        StoreName = "The Daily Bread",
                        Price = 90,
                        OriginalPrice = 180,
                        DiscountPercent = 50,
                        QuantityAvailable = 5,
                        UnitLabel = "boxes",
                        PickupWindow = "6:00–8:00 PM"
                    },
                    new FoodRescueItem
                    {
                        Id = 3,
                        Title = "Roast chicken grain bowl",
                        StoreName = "Green Table",
                        Price = 150,
                        OriginalPrice = 300,
                        DiscountPercent = 50,
                        QuantityAvailable = 2,
                        UnitLabel = "bowls",
                        PickupWindow = "4:00–6:00 PM"
                    },
                    new FoodRescueItem
                    {
                        Id = 4,
                        Title = "Classic margherita pizza",
                        StoreName = "Pizzeria Amore",
                        Price = 180,
                        OriginalPrice = 360,
                        DiscountPercent = 50,
                        QuantityAvailable = 4,
                        UnitLabel = "pizzas",
                        PickupWindow = "7:00–9:00 PM"
                    }
                },
                Steps = new List<RescueStep>
                {
                    new RescueStep
                    {
                        Number = "01",
                        Title = "Find your favourites",
                        Description = "Browse available food from nearby establishments."
                    },
                    new RescueStep
                    {
                        Number = "02",
                        Title = "Confirm your reservation",
                        Description = "Check the quantity, allergens and pickup schedule."
                    },
                    new RescueStep
                    {
                        Number = "03",
                        Title = "Pick up and pay",
                        Description = "Collect on time and pay directly at the store."
                    }
                }
            };

            return View(model);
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
