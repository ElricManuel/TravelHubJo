using Domain.DTO.AdminDtos;
using Domain.Entities;
using Domain.Helpers;
using Microsoft.AspNetCore.Http; // Required for HttpContext

namespace Domain.Services.AdminServices.RouteService
{
    public class RouteService : IRouteService
    {
        private readonly VODContext _db;
        private readonly IHttpContextAccessor _httpContextAccessor; // Added to match Agency logic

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

        public async Task<bool> Create(RouteDto input, string userId)
        {
            var obj = new Route();
            obj.Name = input.Name;
            obj.Price = input.Price; // Receives the '0' from your hidden field

            // --- Save Image to Database as Bytes ---
            if (input.PrivewImage != null && input.PrivewImage.Length > 0)
            {
                using (var memoryStream = new MemoryStream())
                {
                    await input.PrivewImage.CopyToAsync(memoryStream);
                    obj.PrivewImage = memoryStream.ToArray();
                    obj.ImageContentType = input.PrivewImage.ContentType;
                }
            }

            obj.CreatedBy = userId;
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

            // Convert Bytes to Base64 for the UI
            if (entity.PrivewImage != null && entity.PrivewImage.Length > 0)
            {
                string base64Data = Convert.ToBase64String(entity.PrivewImage);
                dto.ImageBase64 = $"data:{entity.ImageContentType};base64,{base64Data}";
            }

            return dto;
        }

        public async Task<bool> Edit(RouteDto input, string userId)
        {
            var obj = _db.Route.FirstOrDefault(r => r.Id == input.Id);
            if (obj == null) return false;

            obj.Name = input.Name;
            obj.Price = input.Price; // Updates to the hidden '0' sent from your UI

            // --- UPDATED IMAGE LOGIC (Matches Agency Logic) ---
            if (input.PrivewImage != null && input.PrivewImage.Length > 0)
            {
                // Case 1: A new file was selected and uploaded
                using (var memoryStream = new MemoryStream())
                {
                    await input.PrivewImage.CopyToAsync(memoryStream);
                    obj.PrivewImage = memoryStream.ToArray();
                    obj.ImageContentType = input.PrivewImage.ContentType;
                }
            }
            else
            {
                // Case 2: Check the raw Request.Form for the "Remove" signal (empty string)
                var form = _httpContextAccessor.HttpContext.Request.Form;
                if (form.ContainsKey("PrivewImage") && form["PrivewImage"] == "")
                {
                    // This clears the image fields in the database
                    obj.PrivewImage = null;
                    obj.ImageContentType = null;
                }
                // Case 3: If key is missing from form, we keep existing image bytes.
            }

            obj.ModifiedBy = userId;
            obj.ModifiedOn = DateTime.Now;
            _db.Route.Update(obj);
            return _db.SaveChanges() > 0;
        }

        public bool Delete(int Id, string userId)
        {
            var obj = _db.Route.FirstOrDefault(r => r.Id == Id);
            if (obj == null) return false;

            obj.IsDeleted = true;
            obj.ModifiedBy = userId;
            obj.ModifiedOn = DateTime.Now;
            _db.Route.Update(obj);
            return _db.SaveChanges() > 0;
        }

        public List<RouteDto> GetDDL()
        {
            return _db.Route.Where(r => r.IsDeleted == false)
                            .Select(a => new RouteDto { Id = a.Id, Name = a.Name })
                            .ToList();
        }
    }
}