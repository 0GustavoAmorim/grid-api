using System.ComponentModel.DataAnnotations.Schema;

namespace Grid.Domain.Entities
{
    [Table("challenge_leaderboard")]
    public class ChallengeLeaderboard : BaseEntity
    {
        public Profile Profile { get; set; } = null!;
        public int Position { get; set; }
        public TimeOnly BestTime { get; set; }
    }
}
