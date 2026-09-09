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
        public string Name { get; set; } = string.Empty;
        public string Details { get; set; } = string.Empty;
        public string AgencyName { get; set; } = string.Empty;
        public int Agencynumber { get; set; }

        public string? AgencyImageBase64 { get; set; }

        public string RouteName { get; set; } = string.Empty;
        public int NoOfSeats { get; set; }
        public DateTime Date { get; set; }
        public bool IsBooked { get; set; }

        // Use DTO for reservations to avoid entity/DTO conversion errors and JSON cycles
        public List<TripReservationDto> Reservations { get; set; } = new();
    }
}