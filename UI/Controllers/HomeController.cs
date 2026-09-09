using Domain.DTO.UIDtos;
using Domain.Entities;
using Domain.Services.UIServices.TripService;
using Domain.Services.UIServices.RouteService;
using Domain.Services.UIServices.HomeService;
using Domain.Services.UIServices.AgencyService; // Added
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Linq;
using UI.Models;

namespace UI.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IHomeService _homeService;
        private readonly ITripsService _tripsService;
        private readonly IRouteService _routeService;
        private readonly IAgencyService _agencyService; // Added
        private readonly UserManager<User> _userManager;

        public HomeController(
            ILogger<HomeController> logger,
            IHomeService homeService,
            IRouteService routeService,
            ITripsService tripsService,
            IAgencyService agencyService, // Added
            UserManager<User> userManager)
        {
            _logger = logger;
            _homeService = homeService;
            _routeService = routeService;
            _tripsService = tripsService;
            _agencyService = agencyService; // Added
            _userManager = userManager;
        }

        // --- FIXED ACTION: Shows all agencies regardless of trips ---
        public IActionResult Agencies()
        {
            ViewData["Title"] = "Agencies";

            // This calls your AgencyService which queries the Agencies table directly
            var agencies = _agencyService.GetAgencys();

            return View(agencies);
        }

        public async Task<IActionResult> AgencyDetails(int id)
        {
            ViewData["Title"] = "Agency Details";
            var user = await _userManager.GetUserAsync(User);

            // This returns a single AgencyDto object
            var agencyDetails = _agencyService.GetById(id);

            if (agencyDetails == null) return RedirectToAction("Agencies");

            ViewBag.UserId = user?.Id;
            return View(agencyDetails);
        }
        // --- OTHER ACTIONS REMAINING UNCHANGED ---
        // Remove the old Index() without parameters and keep only this one:
        public async Task<IActionResult> Index(string destination, DateTime? departureDate, string tourType)
        {
            // 1. Fetch real routes for the search dropdown
            var availableRoutes = _routeService.GetRoute();
            ViewBag.Destinations = availableRoutes.Select(r => r.Name).Distinct().OrderBy(n => n).ToList();

            // 2. Fetch trips from service
            var trips = _tripsService.GetTrips();
            var user = await _userManager.GetUserAsync(User);

            // 3. Extract unique Tour Types (Categories) from trips if they exist
            // If you don't have a category field yet, you can hardcode or skip this part
            ViewBag.TourTypes = new List<string> { "Adventure", "Cultural", "Relaxation" };

            // 4. Apply Filtering logic based on real data
            if (!string.IsNullOrEmpty(destination))
            {
                trips = trips.Where(t => t.RouteName.Equals(destination, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            if (departureDate.HasValue)
            {
                trips = trips.Where(t => t.Date.Date == departureDate.Value.Date).ToList();
            }

            ViewBag.UserId = user?.Id;
            return View(trips);
        }
        public IActionResult Routes()
        {
            ViewData["Title"] = "Routes";
            return View(_routeService.GetRoute());
        }

        public async Task<IActionResult> RouteDetails(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            var route = _routeService.GetRoute().FirstOrDefault(r => r.Id == id);
            if (route == null) return RedirectToAction("Routes");

            ViewBag.Route = route;
            ViewData["Title"] = route.Name;
            ViewBag.UserId = user?.Id;
            return View(_routeService.GetTrips(id, user?.Id));
        }

        [HttpGet]
        public async Task<IActionResult> Booking(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            var trip = _tripsService.GetTrips().FirstOrDefault(t => t.Id == id);
            if (trip == null) return RedirectToAction("Index");
            ViewBag.UserId = user?.Id;
            return View(trip);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Booking([FromForm] int TripId, [FromForm] int adults)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { status = false, message = "Login required." });

            var res = await _tripsService.ReserveTrip(TripId, user.Id, adults);
            return Json(new { status = res, message = res ? "Success!" : "Failed." });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelReserveTrip([FromForm] int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Json(new { status = false, message = "Login required." });

            try
            {
                // Use the correct method name from ITripsService
                var success = await _tripsService.Cancel(id, user.Id);
                return Json(new { status = success, message = success ? "Booking canceled." : "Failed to cancel booking." });
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error cancelling reservation {ReservationId}", id);
                return Json(new { status = false, message = "Server error while cancelling booking." });
            }
        }

        public IActionResult FAQ() => View(_homeService.GetFAQs());
        public IActionResult ContactUs() => View(new FeedbackDto());

        [HttpPost]
        public async Task<IActionResult> ContactUs(FeedbackDto data)
        {
            if (await _homeService.InsertFeeback(data)) return RedirectToAction("ContactUs");
            return View(data);
        }

        public IActionResult AboutUs() => View();
        public IActionResult Privacy() => View();
        public IActionResult TermsAndCondition()
        {
            return View();
        }
        public IActionResult ErrorPage()
        {
            return View();
        }
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}