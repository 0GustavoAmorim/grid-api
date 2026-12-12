namespace Grid.Application.DTOs.Responses
{
    public class CreateRouteResponse
    {
        public Guid RouteId { get; set; }
        public string RouteName { get; set; } = null!;
        public decimal DistanceMeters { get; set; }
        public string StartLocationName { get; set; } = null!;
        public string EndLocationName { get; set; } = null!;
        public bool IsPublic { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }
}
