using System.ComponentModel.DataAnnotations.Schema;

namespace Grid.Domain.Entities
{
    [Table("rp_transaction")]
    public class RpTransaction : BaseEntity
    {
        public Profile Profile { get; set; } = null!;
        public RpRewardType RpRewardType { get; set; } = null!;
        public int Amount { get; set; }
        public Guid ReferenceId { get; set; }
        public string ReferenceType { get; set; } = null!;
    }
}
