using Domain.Entities;
using System;
using System.Collections.Generic;

namespace Domain.DTO.UIDtos
{
    public class TripsDto
    {
        public int Id { get; set; }
        public double Price { get; set; }
        public int RouteId { get; set; }
        public int AgencyId { get; set; }
        public string Name { get; set; }
        public string Details { get; set; }
        public string AgencyName { get; set; }
        public int Agencynumber { get; set; }

        // CHANGED:
        public string? AgencyImageBase64 { get; set; }

        public string RouteName { get; set; }
        public int NoOfSeats { get; set; }
        public DateTime Date { get; set; }
        public bool IsBooked { get; set; }
        public List<TripReservation> Reservations { get; set; } = new();
    }
}