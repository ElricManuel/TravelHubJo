using System; // Required for DateTime
using System.Collections.Generic; // Required for ICollection

namespace Domain.Entities
{
    public class Trips : AuditEntity
    {
        public int Id { get; set; }
        public int NoOfSeats { get; set; }
        public string Name { get; set; }
        public DateTime Date { get; set; }
        public string Details { get; set; }

        // Trip-specific price (moved from depending on Route.Price)
        public double Price { get; set; }

        // Foreign Keys
        public int RouteId { get; set; }
        public Route Route { get; set; }

        public int AgencyId { get; set; }
        public Agency Agency { get; set; }

        public ICollection<TripReservation> Reservations { get; set; } = new List<TripReservation>();
    }
}