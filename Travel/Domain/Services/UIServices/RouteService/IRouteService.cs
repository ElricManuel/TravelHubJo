using Domain.DTO.UIDtos;
using System.Collections.Generic;

namespace Domain.Services.UIServices.RouteService
{
    public interface IRouteService
    {
        List<RouteDto> GetHomeRoutes();
        List<TripsDto> GetTrips(int RouteId, string userId = null);
        List<RouteDto> GetRoute();
    }
}