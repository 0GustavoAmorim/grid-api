using System.ComponentModel.DataAnnotations.Schema;

namespace Grid.Domain.Entities
{
    [Table("challenge_attempt")]
    public class ChallengeAttempt : BaseEntity
    {
        public Challenge Challenge { get; set; } = null!;
        public Profile Profile { get; set; } = null!;
        public TimeOnly AttemptTime { get; set; }
        public DateTime AttemptAt { get; set; }
    }
}
