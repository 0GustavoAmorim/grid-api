using Grid.Application.DTOs.Requests;
using Grid.Application.DTOs.Responses;

namespace Grid.Application.Interfaces
{
    public interface IRouteService
    {
        public Task<CreateRouteResponse> CreateRoute(CreateRouteRequest RouteReq, CancellationToken cancellationToken = default);
    }
}
