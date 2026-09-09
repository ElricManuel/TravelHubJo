using Domain.DTO.UIDtos;

namespace Domain.Services.UIServices.TripService
{
    public interface ITripsService
    {
        List<TripsDto> GetTrips(string userId = null);

        Task<bool> ReserveTrip(int tripId, string userId, int seatCount);

        Task<bool> Cancel(int tripId, string userId);
        List<TripsDto> GetTripsByAgencyId(int agencyId, string userId = null);
    }
}