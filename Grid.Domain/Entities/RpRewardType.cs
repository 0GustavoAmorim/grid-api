using System.ComponentModel.DataAnnotations.Schema;

namespace Grid.Domain.Entities
{
    [Table("rp_reward_type")]
    public class RpRewardType : BaseEntity
    {
        public string Code { get; set; } = null!;
        public string Description { get; set; } = null!;
        public int BaseAmount { get; set; }
        public bool IsActive { get; set; }
    }
}
