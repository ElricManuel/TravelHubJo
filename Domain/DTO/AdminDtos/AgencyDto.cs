using Microsoft.AspNetCore.Http;
using System.Collections.Generic; // Required for ICollection

namespace Domain.DTO.AdminDtos
{
    public class AgencyDto
    {
        public int Id { get; set; }
        public int RouteId { get; set; }
        public string Details { get; set; }
        public string Password { get; set; }
        public string Email { get; set; }
        public string Name { get; set; }
        public string Address { get; set; }
        public int PhoneNumber { get; set; }
        public IFormFile? ProfileImage { get; set; }
        public string? ImageBase64 { get; set; }
        public ICollection<TripsDto> Trips { get; set; }
    }
}