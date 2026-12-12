using Grid.Application.DTOs;
using Grid.Application.Interfaces;
using Grid.Domain.Entities;
using Grid.Domain.Enums;
using Grid.Domain.Interfaces;

namespace Grid.Application.Services
{
    public class RunService : IRunService
    {
        private readonly IRunRepository _runRepository;

        public RunService(IRunRepository runRepository)
        {
            _runRepository = runRepository;
        }

        public async Task<CreateRunDTO> CreateRunAsync(CreateRunDTO createRunDTO, CancellationToken cancellationToken = default)
        {
            if (!Enum.TryParse<RunStatus>(createRunDTO.Status, true, out var runStatus))
            {
                runStatus = RunStatus.scheduled;
            }

            var now = DateTime.UtcNow;

            var run = new Run
            {
                Id = Guid.NewGuid(),
                CreatedAt = now,
                UpdatedAt = now,
                CreatedByProfileId = createRunDTO.CreatedByProfileId,
                BetAmount = createRunDTO.InitialBet,
                RunDate = createRunDTO.RunDate,
                Status = runStatus,
                Route = new Route { Id = createRunDTO.RouteId },
                Participants =
                [
                    new RunParticipant
                    {
                        BetAmount = createRunDTO.InitialBet,
                        JoinedAt = now,
                        Status = RunParticipantStatus.joined,
                        Profile = new Profile { Id = createRunDTO.CreatedByProfileId }
                    }
                ]
            };

            await _runRepository.CreateRunAsync(run, cancellationToken);

            return createRunDTO;
        }
    }
}
