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

        // Keep Trips non-nullable at runtime to avoid view-side null checks
        public ICollection<TripsDto> Trips { get; set; } = new List<TripsDto>();

        // Added: view expects a Description property — map to existing Details
        public string Description => Details ?? string.Empty;

        // Added: view reads an Attributes property; keep it flexible (can be IDictionary or IEnumerable)
        public object? Attributes { get; set; }
    }
}