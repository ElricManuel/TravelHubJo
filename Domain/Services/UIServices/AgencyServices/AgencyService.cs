using Domain.DTO.UIDtos;
using Domain.Services.UIServices.AgencyService;
using System; // Added for Convert.ToBase64String
using System.Linq; // Added for Select

namespace Domain.Services.UIServices.AgencyService
{
    public class AgencyService : IAgencyService
    {
        private readonly VODContext _db;

        public AgencyService(VODContext db)
        {
            _db = db;
        }

        public List<AgencyDto> GetAgencys()
        {
            // 1. Fetch Raw Data (Bytes)
            var rawData = _db.Agencies.OrderByDescending(x => x.Id)
                .Where(r => r.IsDeleted == false)
                .Select(a => new
                {
                    a.Id,
                    a.Name,
                    a.PhoneNumber,
                    a.Address,
                    a.Details,
                    // Fetch Image Data
                    a.ProfileImage,
                    a.ImageContentType
                }).ToList(); // Execute SQL

            // 2. Map to DTO (Convert to Base64)
            var result = rawData.Select(a => new AgencyDto
            {
                Id = a.Id,
                Name = a.Name,
                PhoneNumber = a.PhoneNumber,
                Address = a.Address,
                Details = a.Details,
                // CONVERT BYTES TO STRING
                ImageBase64 = a.ProfileImage != null && a.ProfileImage.Length > 0
                    ? $"data:{a.ImageContentType};base64,{Convert.ToBase64String(a.ProfileImage)}"
                    : null,
            }).ToList();

            return result;
        }

        public AgencyDto GetById(int id)
        {
            // 1. Fetch Raw Data
            var rawData = _db.Agencies
                .Where(r => r.IsDeleted == false && r.Id == id)
                .Select(a => new
                {
                    a.Id,
                    a.Name,
                    a.PhoneNumber,
                    a.Address,
                    a.Details,
                    a.Email,
                    a.ProfileImage,
                    a.ImageContentType,
                    // Map trips (use trip.Price, not route price)
                    Trips = a.Trips.Where(s => !s.IsDeleted).Select(s => new TripsDto
                    {
                        Id = s.Id,
                        Name = s.Name,
                        AgencyName = s.Agency.Name,
                        RouteName = s.Route.Name,

                        // Use trip-specific price stored on Trips
                        Price = s.Price,

                        Details = s.Details,
                        Date = s.Date,
                        NoOfSeats = s.NoOfSeats,
                        Reservations = s.Reservations.Select(r => new TripReservationDto
                        {
                            TripId = r.TripId,
                            PhoneNumber = r.User != null ? r.User.PhoneNumber : null,
                            UserName = r.User != null ? r.User.UserName : null,
                            UserId = r.UserId,
                            ReservedOn = r.ReservedOn
                        }).ToList()
                    }).ToList()
                }).FirstOrDefault();

            if (rawData == null) return null;

            // 2. Map to DTO
            var result = new AgencyDto
            {
                Id = rawData.Id,
                Name = rawData.Name,
                PhoneNumber = rawData.PhoneNumber,
                Address = rawData.Address,
                Details = rawData.Details,
                Email = rawData.Email,
                ImageBase64 = rawData.ProfileImage != null && rawData.ProfileImage.Length > 0
                    ? $"data:{rawData.ImageContentType};base64,{Convert.ToBase64String(rawData.ProfileImage)}"
                    : null,
                Trips = rawData.Trips
            };

            return result;
        }
        public List<TripsDto> GetRTrips(int SellerId)
        {
            // This method queries Routes and maps to TripsDto, which seems odd,
            // but I'm leaving it as requested since it doesn't involve images.
            var List = _db.Route.OrderByDescending(x => x.Id)
                .Where(r => r.IsDeleted == false && r.Id == SellerId).Select(a => new TripsDto
                {
                    Id = a.Id,
                    Name = a.Name,
                }).ToList();
            return List;
        }
    }
}