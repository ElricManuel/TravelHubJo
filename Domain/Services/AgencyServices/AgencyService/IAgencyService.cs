using Domain.DTO.AdminDtos;
using Domain.Helpers;

namespace Domain.Services.AgencyServices.AgencyService
{
    public interface IAgencyService
    {
        QueryResult<AgencyDto> GetList(SearchCriteria model);
        Task<bool> Create(AgencyDto input, string userId);
        AgencyDto GetById(int Id);
        Task<bool> Edit(AgencyDto input, string userId);
        bool Delete(int Id, string userId);
        List<AgencyDto> GetDDL();
    }
}
