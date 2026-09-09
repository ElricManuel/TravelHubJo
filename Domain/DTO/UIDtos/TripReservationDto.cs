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

        // Added Price so the view can reference r.Price
        public decimal Price { get; set; }
    }
}
