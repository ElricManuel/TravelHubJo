using Domain.DTO.AdminDtos;
using Domain.Helpers;

namespace Domain.Services.AgencyServices.ItemService
{
    public interface ITripsService
    {
        QueryResult<TripsDto> GetList(SearchCriteria model, string userEmail);
        bool Delete(int Id);
        Task<bool> Create(TripsDto input);
        TripsDto GetById(int Id);
        Task<bool> Edit(TripsDto input);
    }
}
