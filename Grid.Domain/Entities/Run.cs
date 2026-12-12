using System.ComponentModel.DataAnnotations.Schema;
using Grid.Domain.Enums;

namespace Grid.Domain.Entities
{
    [Table("run")]
    public class Run : BaseEntity
    {
        public Route Route { get; set; } = null!;
        public List<RunParticipant> Participants { get; set; } = null!;
        public Guid CreatedByProfileId { get; set; }
        public decimal BetAmount { get; set; }
        public DateTime RunDate { get; set; }
        public DateTime StartedAt { get; set; }
        public DateTime FinishedAt { get; set; }
        public RunStatus Status { get; set; }
    }
}
