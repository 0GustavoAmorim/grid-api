using System.ComponentModel.DataAnnotations.Schema;
using Grid.Domain.Enums;

namespace Grid.Domain.Entities
{
    [Table("challenge")]
    public class Challenge : BaseEntity
    {
        public Route Route { get; set; } = null!;
        public ChallengeType ChallengeType { get; set; } = null!;
        public Profile CreatedByProfileId { get; set; } = null!;
        public ChallengeStatus Status { get; set; }
        public bool IsPublic { get; set; }
    }
}
