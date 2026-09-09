using Domain.DTO.AdminDtos;
using Domain.Entities;
using Domain.Helpers;
using Domain.Services.AgencyServices.ItemService;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Agency.Controllers
{
    public class TripsController : Controller
    {
        private readonly UserManager<User> _userManager;
        private readonly ITripsService _service;

        public TripsController(UserManager<User> userManager, ITripsService service)
        {
            _userManager = userManager;
            _service = service;
        }
        public IActionResult Index(SearchCriteria model)
        {
            var email = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Email)?.Value;

            var data = _service.GetList(model, email);
            var res = new TableDto<TripsDto>();
            res.DataList = data.Items.ToList();
            res.TotalCount = (int)Math.Ceiling(Convert.ToDouble(data.TotalCount) / model.PageSize);
            res.PageNumber = model.PageNumber;
            res.Search = model.Search;
            //var email = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Email)?.Value;

            //var data = _service.GetList(model, email);
            //var res = new TableDto<TripsDto>();
            //res.DataList = data.Items.ToList();
            //res.TotalCount = (int)Math.Ceiling(Convert.ToDouble(data.TotalCount) / model.PageSize);
            //res.PageNumber = model.PageNumber;
            //res.Search = model.Search;

            return View(res);
        }
        public IActionResult Create()
        {
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> Create(TripsDto data)
        {
            var agencyId = int.Parse(User.FindFirst("AgencyId").Value);

            data.AgencyId = agencyId;

            var res = await _service.Create(data);

            return Json(new { status = res, message = res ? "" : "حدث خطأ ما" });

        }
        public IActionResult Edit(int Id)
        {
            var res = _service.GetById(Id);
            return View(res);
        }
        [HttpPut]
        public async Task<IActionResult> Edit(TripsDto data)
        {
            var agencyId = int.Parse(User.FindFirst("AgencyId").Value);

            data.AgencyId = agencyId;

            var res = await _service.Edit(data);

            return Json(new { status = res, message = res ? "" : "حدث خطأ ما" });

        }
        [HttpDelete]
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            var res = _service.Delete(id);
            if (res)
                return Json(new { status = true });
            return Json(new { status = false, message = "حدث خطأ ما" });
        }
    }
}
