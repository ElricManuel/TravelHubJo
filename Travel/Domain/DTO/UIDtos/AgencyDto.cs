using System.Collections.Generic;

namespace Domain.DTO.UIDtos
{
    public class AgencyDto
    {
        public int Id { get; set; }
        public string Details { get; set; }
        public string Email { get; set; }
        public string Name { get; set; }
        public string Address { get; set; }

        // CHANGED:
        public string? ImageBase64 { get; set; }

        public int PhoneNumber { get; set; }
        public ICollection<TripsDto> Trips { get; set; }
    }
}