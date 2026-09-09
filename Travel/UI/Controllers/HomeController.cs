using Domain.DTO.UIDtos;
using Domain.Entities;
using Domain.Services.UIServices.TripService;
using Domain.Services.UIServices.RouteService;
using Domain.Services.UIServices.HomeService;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Linq;
using UI.Models;

namespace UI.Controllers
{
    public class HomeController : Controller
    {
        // (Your constructor and other properties are unchanged)
        private readonly ILogger<HomeController> _logger;
        private readonly IHomeService _service;
        private readonly ITripsService _TripService;
        private readonly IRouteService _RouteService;
        private readonly ITripsService _tripsService;
        private readonly UserManager<User> _userManager;

        public HomeController(ILogger<HomeController> logger, IHomeService service, ITripsService auction, IRouteService category, ITripsService tripsService, UserManager<User> userManager)
        {
            _logger = logger;
            _service = service;
            _TripService = auction;
            _RouteService = category;
            _tripsService = tripsService;
            _userManager = userManager;
        }

        // (Index is unchanged)
        public async Task<IActionResult> Index()
        {
            var res = _tripsService.GetTrips();
            var user = await _userManager.GetUserAsync(User);
            ViewBag.UserId = user?.Id;
            return View(res);
        }

        // --- THIS ACTION IS NOW FIXED ---
        // (Because GetTrips now includes AgencyId)
        public IActionResult Agencies()
        {
            ViewData["Title"] = "Agencies";
            var allTrips = _tripsService.GetTrips();
            var agencies = allTrips
                .GroupBy(t => t.AgencyId)
                .Select(g => g.First())
                .ToList();
            return View(agencies);
        }

        // --- THIS ACTION IS MODIFIED ---
        public async Task<IActionResult> AgencyDetails(int id) // id is the AgencyId
        {
            var user = await _userManager.GetUserAsync(User);

            // This now efficiently gets ONLY the trips for the selected agency
            var agencyTrips = _tripsService.GetTripsByAgencyId(id, user?.Id);

            var agencyName = agencyTrips.FirstOrDefault()?.AgencyName ?? "Agency Details";
            ViewData["Title"] = agencyName;

            // Pass the user ID to the view
            ViewBag.UserId = user?.Id;

            return View(agencyTrips);
        }

        // (Your other actions: Routes, RouteDetails, Booking, etc. are unchanged)
        public IActionResult Routes()
        {
            ViewData["Title"] = "Routes";
            var model = _RouteService.GetRoute();
            return View(model);
        }

        public async Task<IActionResult> RouteDetails(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            var route = _RouteService.GetRoute().FirstOrDefault(r => r.Id == id);
            if (route == null)
            {
                return RedirectToAction("Routes");
            }
            ViewBag.Route = route;
            ViewData["Title"] = route.Name;

            // Pass the user ID to the view
            ViewBag.UserId = user?.Id;

            var trips = _RouteService.GetTrips(id, user?.Id);
            return View(trips);
        }

        [HttpGet]
        public async Task<IActionResult> Booking(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            ViewBag.UserId = user?.Id;
            var allTrips = _tripsService.GetTrips();
            var trip = allTrips.FirstOrDefault(t => t.Id == id);
            if (trip == null)
            {
                return RedirectToAction("Index");
            }
            return View(trip);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Booking([FromForm] int TripId, [FromForm] int adults)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Json(new { status = false, message = "You must be logged in to book a trip." });
            }
            var res = await _tripsService.ReserveTrip(TripId, user.Id, adults);
            if (res)
            {
                string message = (adults > 1) ? $"Successfully booked {adults} seats!" : "Successfully booked 1 seat!";
                return Json(new { status = true, message = message });
            }
            else
            {
                return Json(new { status = false, message = "Not enough available seats for the selected amount." });
            }
        }
        [HttpPut]
        public async Task<IActionResult> ReserveTrip(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Json(new { status = false, message = "User is not logged in." });
            ViewBag.UserId = user?.Id;
            var res = await _tripsService.ReserveTrip(id, user.Id, 1);
            if (res)
                return Json(new { status = true });
            return Json(new { status = false, message = "No available seats to reserve, booking is full." });
        }
        [HttpPut]
        public async Task<IActionResult> CancelReserveTrip(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Json(new { status = false, message = "User is not logged in." });
            var res = await _tripsService.Cancel(id, user.Id);
            if (res)
                return Json(new { status = true });
            return Json(new { status = false, message = "An error occurred." });
        }
        public IActionResult FAQ()
        {
            var res = _service.GetFAQs();
            return View(res);
        }
        public IActionResult ContactUs()
        {
            return View(new FeedbackDto());
        }
        [HttpPost]
        public async Task<IActionResult> ContactUs(FeedbackDto data)
        {
            var result = await _service.InsertFeeback(data);
            if (result)
                return RedirectToAction("ContactUs");
            return View(data);
        }
        public IActionResult AboutUs()
        {
            return View();
        }
        public IActionResult Privacy()
        {
            return View();
        }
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