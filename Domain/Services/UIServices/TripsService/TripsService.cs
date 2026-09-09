using Domain.DTO.UIDtos;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TripReservationDto = Domain.Entities.TripReservationDto;

namespace Domain.Services.UIServices.TripService
{
    public class TripsService : ITripsService
    {
        private readonly VODContext _db;

        public TripsService(VODContext db)
        {
            _db = db;
        }

        public List<TripsDto> GetTrips(string userId = null)
        {
            // 1. Fetch Raw Data
            var rawData = _db.Trips
                .Where(r => r.IsDeleted == false)
                .Include(t => t.Agency)
                .Include(t => t.Route)
                .Select(a => new
                {
                    a.Id,
                    a.Name,
                    AgencyName = a.Agency.Name,
                    a.Agency.PhoneNumber,
                    // Fetch Image Data
                    AgencyProfileImage = a.Agency.ProfileImage,
                    AgencyImageContentType = a.Agency.ImageContentType,
                    RouteName = a.Route.Name,
                    a.NoOfSeats,
                    a.Date,
                    a.Details,
                    // Use trip-specific price
                    TripSpecificPrice = a.Price,
                    a.AgencyId,
                    a.RouteId,
                    Reservations = a.Reservations.Select(r => new { r.UserId }).ToList()
                }).ToList(); // Execute SQL

            // 2. Map to DTO
            var result = rawData.Select(a => new TripsDto
            {
                Id = a.Id,
                Name = a.Name,
                AgencyName = a.AgencyName,
                Agencynumber = a.PhoneNumber,
                // CONVERT BYTES TO STRING
                AgencyImageBase64 = a.AgencyProfileImage != null && a.AgencyProfileImage.Length > 0
                    ? $"data:{a.AgencyImageContentType};base64,{Convert.ToBase64String(a.AgencyProfileImage)}"
                    : null,
                RouteName = a.RouteName,
                NoOfSeats = a.NoOfSeats,
                Date = a.Date,
                Details = a.Details,
                Price = a.TripSpecificPrice,
                IsBooked = userId != null && a.Reservations.Any(r => r.UserId == userId),
                AgencyId = a.AgencyId,
                RouteId = a.RouteId,
                Reservations = a.Reservations.Select(r => new Domain.DTO.UIDtos.TripReservationDto { UserId = r.UserId }).ToList()
            }).ToList();

            return result;
        }

        public List<TripsDto> GetTripsByAgencyId(int agencyId, string userId = null)
        {
            // 1. Fetch Raw Data
            var rawData = _db.Trips
                .Where(r => r.IsDeleted == false && r.AgencyId == agencyId)
                .Include(t => t.Agency)
                .Include(t => t.Route)
                .OrderByDescending(t => t.Date)
                .Select(a => new
                {
                    a.Id,
                    a.Name,
                    AgencyName = a.Agency.Name,
                    a.Agency.PhoneNumber,
                    AgencyProfileImage = a.Agency.ProfileImage,
                    AgencyImageContentType = a.Agency.ImageContentType,
                    RouteName = a.Route.Name,
                    a.NoOfSeats,
                    a.Date,
                    a.Details,
                    TripSpecificPrice = a.Price,
                    a.AgencyId,
                    a.RouteId,
                    Reservations = a.Reservations.Select(r => new { r.UserId }).ToList()
                }).ToList(); // Execute SQL

            // 2. Map to DTO
            return rawData.Select(a => new TripsDto
            {
                Id = a.Id,
                Name = a.Name,
                AgencyName = a.AgencyName,
                Agencynumber = a.PhoneNumber,
                AgencyImageBase64 = a.AgencyProfileImage != null && a.AgencyProfileImage.Length > 0
                    ? $"data:{a.AgencyImageContentType};base64,{Convert.ToBase64String(a.AgencyProfileImage)}"
                    : null,
                RouteName = a.RouteName,
                NoOfSeats = a.NoOfSeats,
                Date = a.Date,
                Details = a.Details,
                Price = a.TripSpecificPrice,
                IsBooked = userId != null && a.Reservations.Any(r => r.UserId == userId),
                AgencyId = a.AgencyId,
                RouteId = a.RouteId,
                Reservations = a.Reservations.Select(r => new Domain.DTO.UIDtos.TripReservationDto
                {
                    UserId = r.UserId
                }).ToList()
            }).ToList();
        }

        // (Methods below are unchanged as requested)
        public async Task<bool> ReserveTrip(int tripId, string userId, int seatCount)
        {
            var trip = await _db.Trips.Include(t => t.Reservations).FirstOrDefaultAsync(t => t.Id == tripId);
            if (trip == null) return false;
            var currentReservations = trip.Reservations.Count;
            var availableSeats = trip.NoOfSeats - currentReservations;
            if (availableSeats < seatCount) return false;
            for (int i = 0; i < seatCount; i++)
            {
                _db.TripReservations.Add(new TripReservation { TripId = tripId, UserId = userId });
            }
            return await _db.SaveChangesAsync() > 0;
        }

        public async Task<bool> Cancel(int tripId, string userId)
        {
            var reservations = await _db.TripReservations.Where(r => r.TripId == tripId && r.UserId == userId).ToListAsync();
            if (reservations == null || !reservations.Any()) return false;
            _db.TripReservations.RemoveRange(reservations);
            return await _db.SaveChangesAsync() > 0;
        }
    }
}