using System;
using System.Collections.Generic;
using Domain.Entities; // Ideally remove this dependency if possible, but it's okay for now

namespace Domain.DTO.AdminDtos
{
    public class TripsDto
    {
        public int Id { get; set; }
        public double Price { get; set; }
        public int NoOfSeats { get; set; }
        public string Name { get; set; }
        public string Details { get; set; }
        public int RouteId { get; set; }
        public int AgencyId { get; set; }
        public string AgencyName { get; set; }
        public string RouteName { get; set; }
        public DateTime Date { get; set; }

        // Use DTOs for reservations to avoid JSON cycles
        public List<TripReservationDto> Reservations { get; set; } = new();
    }
}