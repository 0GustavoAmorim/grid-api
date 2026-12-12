using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Grid.Domain.Enums;

namespace Grid.Domain.Entities
{
    [Table("run_participant")]
    public class RunParticipant
    {
        public Run Run { get; set; } = null!;
        public Profile Profile { get; set; } = null!;
        public decimal BetAmount { get; set; }
        public DateTime JoinedAt { get; set; }
        public int? FinalPosition { get; set; }
        public TimeSpan FinishTime { get; set; }
        public RunParticipantStatus Status { get; set; }
    }
}
