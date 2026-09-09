using Domain.DTO.AdminDtos;
using Domain.Entities;
using Domain.Helpers;
using System.IO; // Required for MemoryStream

namespace Domain.Services.AgencyServices.AgencyService
{
    public class AgencyService : IAgencyService
    {
        private readonly VODContext _db;
        // Removed StorageConnection

        public AgencyService(VODContext db)
        {
            _db = db;
        }

        public QueryResult<AgencyDto> GetList(SearchCriteria model)
        {
            var res = _db.Agencies
                .WhereIf(!string.IsNullOrEmpty(model.Search), r => r.Name.Contains(model.Search))
                .Where(r => r.IsDeleted == false)
                .OrderByDescending(r => r.Id)
                .Select(r => new AgencyDto
                {
                    Id = r.Id,
                    Name = r.Name,
                    Email = r.Email,
                    PhoneNumber = r.PhoneNumber,
                }).ToQueryResult(model.PageNumber, model.PageSize);
            return res;
        }

        public async Task<bool> Create(AgencyDto input, string userId)
        {
            var obj = new Agency();
            obj.Name = input.Name;
            obj.Email = input.Email;
            obj.Address = input.Address;
            obj.PhoneNumber = input.PhoneNumber;
            obj.Password = input.Password;
            obj.Details = input.Details;

            // --- MODIFIED: Save Image as Bytes ---
            if (input.ProfileImage != null && input.ProfileImage.Length > 0)
            {
                using (var memoryStream = new MemoryStream())
                {
                    await input.ProfileImage.CopyToAsync(memoryStream);
                    obj.ProfileImage = memoryStream.ToArray();
                    obj.ImageContentType = input.ProfileImage.ContentType;
                }
            }
            // -------------------------------------

            obj.CreatedBy = userId;
            obj.CreatedOn = DateTime.Now;
            _db.Agencies.Add(obj);
            return _db.SaveChanges() > 0;
        }

        public AgencyDto GetById(int Id)
        {
            // Fetch Entity First
            var entity = _db.Agencies.FirstOrDefault(r => r.Id == Id);
            if (entity == null) return null;

            // Map to DTO
            var dto = new AgencyDto
            {
                Id = entity.Id,
                Name = entity.Name,
                Email = entity.Email,
                Address = entity.Address,
                PhoneNumber = entity.PhoneNumber,
                Password = entity.Password,
                Details = entity.Details,
            };

            // Convert Bytes to Base64 for Display
            if (entity.ProfileImage != null && entity.ProfileImage.Length > 0)
            {
                string base64Data = Convert.ToBase64String(entity.ProfileImage);
                dto.ImageBase64 = $"data:{entity.ImageContentType};base64,{base64Data}";
            }

            return dto;
        }

        public async Task<bool> Edit(AgencyDto input, string userId)
        {
            var obj = _db.Agencies.FirstOrDefault(r => r.Id == input.Id);
            if (obj == null) return false;

            obj.Name = input.Name;
            obj.Email = input.Email;
            obj.Address = input.Address;
            obj.PhoneNumber = input.PhoneNumber;
            obj.Password = input.Password;
            obj.Details = input.Details;

            // --- MODIFIED: Update Image Bytes ---
            if (input.ProfileImage != null && input.ProfileImage.Length > 0)
            {
                using (var memoryStream = new MemoryStream())
                {
                    await input.ProfileImage.CopyToAsync(memoryStream);
                    obj.ProfileImage = memoryStream.ToArray();
                    obj.ImageContentType = input.ProfileImage.ContentType;
                }
            }
            // ------------------------------------

            obj.ModifiedBy = userId;
            obj.ModifiedOn = DateTime.Now;
            _db.Agencies.Update(obj);
            return _db.SaveChanges() > 0;
        }

        public bool Delete(int Id, string userId)
        {
            var obj = _db.Agencies.FirstOrDefault(r => r.Id == Id);
            if (obj == null) return false;

            obj.IsDeleted = true;
            obj.ModifiedBy = userId;
            obj.ModifiedOn = DateTime.Now;
            _db.Agencies.Update(obj);
            return _db.SaveChanges() > 0;
        }

        public List<AgencyDto> GetDDL()
        {
            return _db.Agencies.Where(r => r.IsDeleted == false).Select(a => new AgencyDto { Id = a.Id, Name = a.Name }).ToList();
        }
    }
}