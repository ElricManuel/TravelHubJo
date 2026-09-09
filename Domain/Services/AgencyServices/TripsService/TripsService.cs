using Domain.DTO.AdminDtos;
using Domain.Entities;
using Domain.Helpers;
using Domain.Services.AgencyServices.ItemService;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Domain.Services.AgencyServices.Tripservice
{
    public class TripsService : ITripsService
    {
        private readonly VODContext _db;

        public TripsService(VODContext db)
        {
            _db = db;
        }

        public QueryResult<TripsDto> GetList(SearchCriteria model, string userEmail)
        {
            var res = _db.Trips
                .Include(r => r.Agency)
                .Include(r => r.Route)
                .Include(r => r.Reservations).ThenInclude(r => r.User)
                .WhereIf(!string.IsNullOrEmpty(model.Search), r => r.Route.Name.Contains(model.Search) || r.Agency.Name.Contains(model.Search))
                .Where(r => r.IsDeleted == false)
                .Where(r => r.Agency != null && r.Agency.Email == userEmail).OrderByDescending(r => r.Id)
                .Select(r => new TripsDto
                {
                    Id = r.Id,
                    Name = r.Name,
                    Date = r.Date,
                    AgencyName = r.Agency.Name,
                    RouteName = r.Route.Name,
                    // Pull price from trip itself
                    Price = r.Price,
                    NoOfSeats = r.NoOfSeats,
                    Details = r.Details,
                    Reservations = r.Reservations.Select(res => new TripReservationDto
                    {
                        PhoneNumber = res.User != null ? res.User.PhoneNumber : "",
                        UserName = res.User != null ? (res.User.FirstName + " " + res.User.LastName) : "",
                        UserId = res.UserId,
                        ReservedOn = res.ReservedOn
                    }).ToList()
                })
                .ToQueryResult(model.PageNumber, model.PageSize);

            return res;
        }

        public async Task<bool> Create(TripsDto input)
        {
            var obj = new Trips();
            obj.Name = input.Name;
            obj.Date = input.Date;
            obj.AgencyId = input.AgencyId;
            obj.RouteId = input.RouteId;
            obj.Details = input.Details;
            obj.NoOfSeats = input.NoOfSeats;
            // Save trip-specific price
            obj.Price = input.Price;

            obj.CreatedBy = "Agency Portal";
            obj.CreatedOn = DateTime.Now;
            _db.Trips.Add(obj);

            return await _db.SaveChangesAsync() > 0;
        }

        public TripsDto GetById(int Id)
        {
            var obj = _db.Trips.Where(r => r.Id == Id).Select(a => new TripsDto
            {
                Id = a.Id,
                Name = a.Name,
                Date = a.Date,
                NoOfSeats = a.NoOfSeats,
                AgencyId = a.AgencyId,
                RouteId = a.RouteId,
                Details = a.Details,
                Price = a.Price
            }).FirstOrDefault();
            return obj;
        }

        public async Task<bool> Edit(TripsDto input)
        {
            var obj = _db.Trips.FirstOrDefault(r => r.Id == input.Id);
            if (obj == null) return false;

            obj.Name = input.Name;
            obj.Date = input.Date;
            obj.AgencyId = input.AgencyId;
            obj.RouteId = input.RouteId;
            obj.NoOfSeats = input.NoOfSeats;
            obj.Details = input.Details;

            // IMPORTANT: update trip-specific price (was missing)
            obj.Price = input.Price;

            obj.ModifiedBy = "System";
            obj.ModifiedOn = DateTime.Now;
            _db.Trips.Update(obj);
            return await _db.SaveChangesAsync() > 0;
        }

        public bool Delete(int Id)
        {
            var obj = _db.Trips.FirstOrDefault(r => r.Id == Id);
            if (obj == null) return false;

            obj.IsDeleted = true;
            obj.ModifiedBy = "System";
            obj.ModifiedOn = DateTime.Now;
            _db.Trips.Update(obj);
            return _db.SaveChanges() > 0;
        }
    }
}