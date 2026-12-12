using Grid.Application.Services;
using Grid.Domain.Entities;
using Grid.Infrastructure.Data;

namespace Grid.Infrastructure.Repositories
{
    public class RouteRepository : IRouteRepository
    {
        private readonly AppDbContext _appDbContext;
        public RouteRepository(AppDbContext appDbContext)
        {
            _appDbContext = appDbContext;
        }

        public async Task<Route> CreateRouteAsync(Route route, CancellationToken cancellationToken = default)
        {
            _appDbContext.Routes.Add(route);
            await _appDbContext.SaveChangesAsync(cancellationToken);
            return route;
        }
    }
}
