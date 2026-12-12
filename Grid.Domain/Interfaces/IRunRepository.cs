using Grid.Domain.Entities;

namespace Grid.Domain.Interfaces
{
    public interface IRunRepository
    {
        Task<Run> CreateRunAsync(Run run, CancellationToken cancellationToken = default);
        Task<Run?> GetRunByIdAsync(Guid runId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<Run>> GetByProfileIdAsync(Guid profileId, CancellationToken cancellationToken = default);
        Task<Run> UpdateRunAsync(Run run, CancellationToken cancellationToken = default);
        Task DeleteRunAsync(Guid runId, CancellationToken cancellationToken = default);
    }
}
