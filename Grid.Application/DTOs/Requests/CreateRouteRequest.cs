using NetTopologySuite.Geometries;

namespace Grid.Application.DTOs.Requests
{
    public class CreateRouteRequest
    {
        public string RouteName { get; set; }
        public string StartLocationName { get; set; }
        public CordinatesDTO StartLocation { get; set; }
        public string EndLocationName { get; set; }
        public CordinatesDTO EndLocation { get; set; }
        public List<CordinatesDTO> PathPoints { get; set; }

    }
}
