using Grid.Application.DTOs.Requests;
using Grid.Application.DTOs.Responses;
using Grid.Application.Interfaces;
using Grid.Application.Interfaces.UserInterfaces;
using Grid.Domain.Entities;
using NetTopologySuite.Geometries;

namespace Grid.Application.Services
{
    public class RouteService : IRouteService
    {
        private readonly IRouteRepository _routeRepository;
        private readonly ICurrentUser _currentUser;

        public RouteService(IRouteRepository routeRepository, ICurrentUser currentUser)
        {
            _routeRepository = routeRepository;
            _currentUser = currentUser;
        }
        public async Task<CreateRouteResponse> CreateRoute(CreateRouteRequest RouteReq, CancellationToken cancellationToken = default)
        {
            var userId = _currentUser.UserId;

            var route = new Route
            {
                CreatedByProfileId = userId,
                Name = RouteReq.RouteName,
                StartLocationName = RouteReq.StartLocationName,
                StartLocation = new Point(new Coordinate(RouteReq.StartLocation.Longitude, RouteReq.StartLocation.Latitude)),
                EndLocationName = RouteReq.EndLocationName,
                EndLocation = new Point(new Coordinate(RouteReq.EndLocation.Longitude, RouteReq.EndLocation.Latitude)),
                RoutePath = new LineString(RouteReq.PathPoints.Select(p => new Coordinate(p.Longitude, p.Latitude)).ToArray())
            };

            var createdRoute = await _routeRepository.CreateRouteAsync(route, cancellationToken);

            return new CreateRouteResponse
            {
                RouteId = createdRoute.Id,
                RouteName = createdRoute.Name,
                DistanceMeters = createdRoute.DistanceMeters,
                StartLocationName = createdRoute.StartLocationName,
                EndLocationName = createdRoute.EndLocationName,
                IsPublic = createdRoute.IsPublic,
                CreatedAtUtc = createdRoute.CreatedAt
            };
        }
    }
}
