using Grid.Domain.Entities;
using Grid.Domain.Interfaces;
using Grid.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Grid.Infrastructure.Repositories
{
    public class RunRepository : IRunRepository
    {
        private readonly AppDbContext _appDbContext;

        public RunRepository(AppDbContext appDbContext)
        {
            _appDbContext = appDbContext;
        }

        public async Task<Run> CreateRunAsync(Run run, CancellationToken cancellationToken = default)
        {
            _appDbContext.Runs.Add(run);
            await _appDbContext.SaveChangesAsync(cancellationToken);
            return run;
        }

        public async Task DeleteRunAsync(Guid runId, CancellationToken cancellationToken = default)
        {
            var run = await _appDbContext.Runs.FirstOrDefaultAsync(r => r.Id == runId, cancellationToken);
            if (run is null)
            {
                return;
            }

            _appDbContext.Runs.Remove(run);
            await _appDbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<Run>> GetByProfileIdAsync(Guid profileId, CancellationToken cancellationToken = default)
        {
            return await _appDbContext.Runs
                .Include(r => r.Participants)
                .Where(r => r.Participants.Any(p => p.Profile.Id == profileId))
                .ToListAsync(cancellationToken);
        }

        public async Task<Run?> GetRunByIdAsync(Guid runId, CancellationToken cancellationToken = default)
        {
            return await _appDbContext.Runs
                .Include(r => r.Participants)
                .FirstOrDefaultAsync(r => r.Id == runId, cancellationToken);
        }

        public async Task<Run> UpdateRunAsync(Run run, CancellationToken cancellationToken = default)
        {
            _appDbContext.Runs.Update(run);
            await _appDbContext.SaveChangesAsync(cancellationToken);
            return run;
        }
    }
}
