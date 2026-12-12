// Grid.Application/DTOs/CreateRunDTO.cs
using Grid.Domain.Entities;

namespace Grid.Application.DTOs
{
    public class CreateRunDTO
    {
        public Guid RouteId { get; set; }
        public Guid CreatedByProfileId { get; set; }
        public List<RunParticipant> Participants { get; set; }
        public DateTime RunDate { get; set; }
        public int InitialBet { get; set; }
        public string Status { get; set; } = "scheduled";
    }
}