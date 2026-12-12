using Grid.Application.DTOs;

namespace Grid.Application.Interfaces
{
    public interface IRunService
    {
        public Task<CreateRunDTO> CreateRunAsync(CreateRunDTO createRunDTO, CancellationToken cancellationToken = default);
    }
}
