using System.ComponentModel.DataAnnotations.Schema;
using NetTopologySuite.Geometries;

namespace Grid.Domain.Entities
{
    [Table("route")]
    public class Route : BaseEntity
    {
        public Guid CreatedByProfileId { get; set; }
        public string Name { get; set; } = null!;
        public decimal DistanceMeters { get; set; }
        public Point StartLocation { get; set; } = null!;
        public Point EndLocation { get; set; } = null!;
        public string StartLocationName { get; set; } = null!;
        public string EndLocationName { get; set; } = null!;
        public LineString RoutePath { get; set; } = null!;
        public bool IsPublic { get; set; }
    }
}
