using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Domain.Entities;

namespace UI.Models
{
    public class ChangePasswordViewModel
    {
        // Existing Password Fields
        [Required(ErrorMessage = "Current password is required.")]
        [DataType(DataType.Password)]
        public string CurrentPassword { get; set; } = string.Empty;

        // Alias so views that refer to OldPassword still bind correctly
        public string OldPassword
        {
            get => CurrentPassword;
            set => CurrentPassword = value;
        }

        [DataType(DataType.Password)]
        public string NewPassword { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Compare("NewPassword", ErrorMessage = "The new password and confirmation do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;

        // Display helpers
        public string? UserFullName { get; set; }
        public int ActiveReservationsCount { get; set; } = 0;

        // Editable profile fields
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;

        // Add email and phone so the view can bind them
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;

        // Recent reservations to show booked trips
        public List<TripReservationDto>? RecentReservations { get; set; } = new List<TripReservationDto>();
    }
}