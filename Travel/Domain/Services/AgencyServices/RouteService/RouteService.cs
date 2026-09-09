using Domain.DTO.AdminDtos;
using Domain.Entities;
using Domain.Helpers;
using System.IO; // Required for MemoryStream

namespace Domain.Services.AgencyServices.RouteService
{
    public class RouteService : IRouteService
    {
        private readonly VODContext _db;
        // Removed StorageConnection

        public RouteService(VODContext db)
        {
            _db = db;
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
            obj.Price = input.Price;

            // --- MODIFIED: Save Image as Bytes ---
            if (input.PrivewImage != null && input.PrivewImage.Length > 0)
            {
                using (var memoryStream = new MemoryStream())
                {
                    await input.PrivewImage.CopyToAsync(memoryStream);
                    obj.PrivewImage = memoryStream.ToArray();
                    obj.ImageContentType = input.PrivewImage.ContentType;
                }
            }
            // -------------------------------------

            obj.CreatedBy = "System";
            obj.CreatedOn = DateTime.Now;
            _db.Route.Add(obj);
            return _db.SaveChanges() > 0;
        }

        public RouteDto GetById(int Id)
        {
            // Fetch Entity First
            var entity = _db.Route.FirstOrDefault(r => r.Id == Id);
            if (entity == null) return null;

            // Map to DTO
            var dto = new RouteDto
            {
                Id = entity.Id,
                Name = entity.Name,
                Price = entity.Price,
                // Add other fields like endpoints if needed
            };

            // Convert Bytes to Base64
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
            obj.Price = input.Price;

            // --- MODIFIED: Update Image Bytes ---
            if (input.PrivewImage != null && input.PrivewImage.Length > 0)
            {
                using (var memoryStream = new MemoryStream())
                {
                    await input.PrivewImage.CopyToAsync(memoryStream);
                    obj.PrivewImage = memoryStream.ToArray();
                    obj.ImageContentType = input.PrivewImage.ContentType;
                }
            }
            // ------------------------------------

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