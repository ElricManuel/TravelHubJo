using Domain.DTO.AdminDtos;
using Domain.Helpers;

namespace Domain.Services.AgencyServices.RouteService
{
    public interface IRouteService
    {
        QueryResult<RouteDto> GetList(SearchCriteria model);
        Task<bool> Create(RouteDto input);
        RouteDto GetById(int Id);
        Task<bool> Edit(RouteDto input);
        bool Delete(int Id);
        List<RouteDto> GetDDL();
    }
}
