using Domain.DTO.AdminDtos;
using Domain.Entities;
using Domain.Helpers;
using Domain.Services.AdminServices.ItemService;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Admin.Controllers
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
            var data = _service.GetList(model);
            var res = new TableDto<TripsDto>
            {
                DataList = data.Items.ToList(),
                TotalCount = (int)Math.Ceiling(Convert.ToDouble(data.TotalCount) / model.PageSize),
                PageNumber = model.PageNumber,
                Search = model.Search
            };
            return View(res);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(TripsDto data)
        {
            var user = await _userManager.GetUserAsync(User);
            var res = await _service.Create(data, user.Id);
            if (res)
                return Json(new { status = true });

            return Json(new { status = false, message = "حدث خطأ ما أثناء الإضافة" });
        }

        [HttpGet]
        public IActionResult Edit(int Id)
        {
            var res = _service.GetById(Id);
            if (res == null)
            {
                return NotFound();
            }
            // res is of type TripsDto, which matches the View @model
            return View(res);
        }

        [HttpPut]
        public async Task<IActionResult> Edit(TripsDto data)
        {
            var user = await _userManager.GetUserAsync(User);
            var res = await _service.Edit(data, user.Id);
            if (res)
                return Json(new { status = true });

            return Json(new { status = false, message = "حدث خطأ ما أثناء التعديل" });
        }

        [HttpDelete]
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            var res = _service.Delete(id, user.Id);
            if (res)
                return Json(new { status = true });

            return Json(new { status = false, message = "حدث خطأ ما أثناء الحذف" });
        }
    }
}