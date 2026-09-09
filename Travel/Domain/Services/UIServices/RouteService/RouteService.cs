using Domain.DTO.UIDtos;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Domain.Services.UIServices.RouteService
{
    public class RouteService : IRouteService
    {
        private readonly VODContext _db;

        public RouteService(VODContext db)
        {
            _db = db;
        }

        public List<RouteDto> GetHomeRoutes()
        {
            // 1. Fetch Raw Data
            var rawData = _db.Route
                .Where(r => r.IsDeleted == false)
                .OrderBy(x => Guid.NewGuid())
                .Select(a => new
                {
                    a.Id,
                    a.Name,
                    // Fetch Image Data
                    a.PrivewImage,
                    a.ImageContentType
                })
                .Take(10)
                .ToList(); // Execute SQL

            // 2. Map to DTO
            var result = rawData.Select(a => new RouteDto
            {
                Id = a.Id,
                Name = a.Name,
                // CONVERT BYTES TO STRING
                ImageBase64 = a.PrivewImage != null && a.PrivewImage.Length > 0
                    ? $"data:{a.ImageContentType};base64,{Convert.ToBase64String(a.PrivewImage)}"
                    : null,
            }).ToList();

            return result;
        }

        public List<RouteDto> GetRoute()
        {
            // 1. Fetch Raw Data
            var rawData = _db.Route.OrderByDescending(x => x.Id)
                .Where(r => r.IsDeleted == false)
                .Select(a => new
                {
                    a.Id,
                    a.Name,
                    // Fetch Image Data
                    a.PrivewImage,
                    a.ImageContentType
                }).ToList(); // Execute SQL

            // 2. Map to DTO
            var result = rawData.Select(a => new RouteDto
            {
                Id = a.Id,
                Name = a.Name,
                // CONVERT BYTES TO STRING
                ImageBase64 = a.PrivewImage != null && a.PrivewImage.Length > 0
                    ? $"data:{a.ImageContentType};base64,{Convert.ToBase64String(a.PrivewImage)}"
                    : null,
            }).ToList();

            return result;
        }

        public List<TripsDto> GetTrips(int RouteId, string userId = null)
        {
            // 1. Fetch Raw Data
            var rawData = _db.Trips
                .Where(r => r.IsDeleted == false && r.RouteId == RouteId)
                .Include(t => t.Agency)
                .Include(t => t.Route)
                .OrderByDescending(x => x.Date)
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
                    RoutePrice = a.Route.Price,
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
                Price = a.RoutePrice,
                IsBooked = userId != null && a.Reservations.Any(r => r.UserId == userId),
                Reservations = a.Reservations.Select(r => new TripReservation { UserId = r.UserId }).ToList()
            }).ToList();

            return result;
        }
    }
}