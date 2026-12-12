using Grid.Application.DTOs.Requests;
using Grid.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Grid.Api.Controllers
{
    public class RouteController : ControllerBase
    {
        private readonly IRouteService _routeService;

        public RouteController(IRouteService routeService)
        {
            _routeService = routeService;
        }

        public async Task<IActionResult> CreateRoute(CreateRouteRequest RouteReq, CancellationToken cancellationToken = default)
        {
            return Ok(await _routeService.CreateRoute(RouteReq, cancellationToken));
        }

    }
}
