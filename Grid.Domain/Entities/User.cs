using System.ComponentModel.DataAnnotations.Schema;

namespace Grid.Domain.Entities
{
    [Table("app_user")]
    public class User : BaseEntity
    {
        public string Email { get; set; } = null!;
        public string PasswordHash { get; set; } = null!;
    }
}
