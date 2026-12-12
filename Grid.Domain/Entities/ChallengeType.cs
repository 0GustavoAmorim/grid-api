using System.ComponentModel.DataAnnotations.Schema;

namespace Grid.Domain.Entities
{
    [Table("challenge_type")]
    public class ChallengeType : BaseEntity
    {
        public string Code { get; set; } = null!;
        public string Description { get; set; } = null!;
    }
}
