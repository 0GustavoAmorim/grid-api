using Grid.Domain.Entities;

namespace Grid.Application.Services
{
    public interface IRouteRepository
    {
        Task<Route> CreateRouteAsync(Route route, CancellationToken cancellationToken = default);
    }
}