Domain\DTO\UIDtos\TripReservationDto.cs
using System;

namespace Domain.DTO.UIDtos
{
    public class TripReservationDto
    {
        public int TripId { get; set; }
        public string PhoneNumber { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public DateTime ReservedOn { get; set; }
    }
}