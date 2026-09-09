using Domain.DTO.UIDtos;

namespace Domain.Services.UIServices.AgencyService
{
    public interface IAgencyService
    {
        List<AgencyDto> GetAgencys();
        AgencyDto GetById(int id);
        List<TripsDto> GetRTrips(int SellerId);
    }
}
