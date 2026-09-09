using System.Collections.Generic; // Required for ICollection

namespace Domain.Entities
{
    public class Agency : AuditEntity
    {
        public int Id { get; set; }
        public string Details { get; set; }
        public string Email { get; set; }
        public string Password { get; set; }
        public string Name { get; set; }
        public string Address { get; set; }
        public byte[]? ProfileImage { get; set; }
        public string? ImageContentType { get; set; } 
        public int PhoneNumber { get; set; }
        public ICollection<Trips> Trips { get; set; }
    }
}