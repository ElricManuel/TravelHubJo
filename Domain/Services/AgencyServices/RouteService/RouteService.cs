using Domain.DTO.AdminDtos;
using Domain.Entities;
using Domain.Helpers;
using Microsoft.AspNetCore.Http; // Required for HttpContext
using System.IO;

namespace Domain.Services.AgencyServices.RouteService
{
    public class RouteService : IRouteService
    {
        private readonly VODContext _db;
        private readonly IHttpContextAccessor _httpContextAccessor; // To catch the "Remove" signal

        public RouteService(VODContext db, IHttpContextAccessor httpContextAccessor)
        {
            _db = db;
            _httpContextAccessor = httpContextAccessor;
        }

        public QueryResult<RouteDto> GetList(SearchCriteria model)
        {
            var res = _db.Route
                .WhereIf(!string.IsNullOrEmpty(model.Search), r => r.Name.Contains(model.Search))
                .Where(r => r.IsDeleted == false)
                .OrderByDescending(r => r.Id)
                .Select(r => new RouteDto
                {
                    Id = r.Id,
                    Name = r.Name,
                    Price = r.Price,
                }).ToQueryResult(model.PageNumber, model.PageSize);
            return res;
        }

        public async Task<bool> Create(RouteDto input)
        {
            var obj = new Route();
            obj.Name = input.Name;
            obj.Price = 0; // Force price to 0 on creation as per requirement

            if (input.PrivewImage != null && input.PrivewImage.Length > 0)
            {
                using (var memoryStream = new MemoryStream())
                {
                    await input.PrivewImage.CopyToAsync(memoryStream);
                    obj.PrivewImage = memoryStream.ToArray();
                    obj.ImageContentType = input.PrivewImage.ContentType;
                }
            }

            obj.CreatedBy = "System";
            obj.CreatedOn = DateTime.Now;
            _db.Route.Add(obj);
            return _db.SaveChanges() > 0;
        }

        public RouteDto GetById(int Id)
        {
            var entity = _db.Route.FirstOrDefault(r => r.Id == Id);
            if (entity == null) return null;

            var dto = new RouteDto
            {
                Id = entity.Id,
                Name = entity.Name,
                Price = entity.Price,
            };

            if (entity.PrivewImage != null && entity.PrivewImage.Length > 0)
            {
                string base64Data = Convert.ToBase64String(entity.PrivewImage);
                dto.ImageBase64 = $"data:{entity.ImageContentType};base64,{base64Data}";
            }

            return dto;
        }

        public async Task<bool> Edit(RouteDto input)
        {
            var obj = _db.Route.FirstOrDefault(r => r.Id == input.Id);
            if (obj == null) return false;

            obj.Name = input.Name;
            obj.Price = 0; // Force price to 0 on edit as per requirement

            // --- REVISED IMAGE LOGIC (Matching Agency/Route Hidden Logic) ---
            if (input.PrivewImage != null && input.PrivewImage.Length > 0)
            {
                // Case 1: User uploaded a new file
                using (var memoryStream = new MemoryStream())
                {
                    await input.PrivewImage.CopyToAsync(memoryStream);
                    obj.PrivewImage = memoryStream.ToArray();
                    obj.ImageContentType = input.PrivewImage.ContentType;
                }
            }
            else
            {
                // Case 2: Check the raw Request.Form for the explicit "Remove" signal (empty string)
                var form = _httpContextAccessor.HttpContext.Request.Form;
                if (form.ContainsKey("PrivewImage") && form["PrivewImage"] == "")
                {
                    // This clears the image bytes from the database
                    obj.PrivewImage = null;
                    obj.ImageContentType = null;
                }
                // Case 3: If key is missing from form, we keep the existing image (do nothing)
            }

            obj.ModifiedBy = "System";
            obj.ModifiedOn = DateTime.Now;
            _db.Route.Update(obj);
            return _db.SaveChanges() > 0;
        }

        public bool Delete(int Id)
        {
            var obj = _db.Route.FirstOrDefault(r => r.Id == Id);
            if (obj == null) return false;

            obj.IsDeleted = true;
            obj.ModifiedBy = "System";
            obj.ModifiedOn = DateTime.Now;
            _db.Route.Update(obj);
            return _db.SaveChanges() > 0;
        }

        public List<RouteDto> GetDDL()
        {
            return _db.Route.Where(r => r.IsDeleted == false).Select(a => new RouteDto { Id = a.Id, Name = a.Name }).ToList();
        }
    }
}