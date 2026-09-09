using Microsoft.AspNetCore.Http;

namespace Domain.DTO.AdminDtos
{
    public class RouteDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public double Price { get; set; }

        // INPUT: Used for file upload in Create/Edit forms
        public IFormFile? PrivewImage { get; set; }

        // OUTPUT: Used to display the image in the View (converted from bytes)
        // REPLACE 'ImageBase64' WITH THIS:
        public string? ImageBase64 { get; set; }
    }
}