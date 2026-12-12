using System.ComponentModel.DataAnnotations.Schema;

namespace Grid.Domain.Entities
{
    [Table("profile")]
    public class Profile : BaseEntity
    {
        public User UserId { get; set; } = null!;
        public string Nickname { get; set; } = null!;
        public string CarPhotoUrl { get; set; } = null!;
        public string Region { get; set; } = null!;
        public int ReputationPoints { get; set; }
    }
}
