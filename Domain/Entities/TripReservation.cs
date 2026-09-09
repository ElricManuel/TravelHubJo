using System.ComponentModel.DataAnnotations; // Add this using

namespace Domain.Entities
{
    public class TripReservation
    {
        [Key] // Add this attribute to make it the primary key
        public int Id { get; set; } // This is the new Primary Key

        public int TripId { get; set; }
        public Trips Trips { get; set; }

        public string UserId { get; set; }
        public User User { get; set; }

        public DateTime ReservedOn { get; set; } = DateTime.UtcNow; // Good practice to set default
    }

    public class TripReservationDto
    {
        public int TripId { get; set; }
        public string PhoneNumber { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public DateTime ReservedOn { get; set; }
    }
}