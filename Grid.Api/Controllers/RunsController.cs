using Grid.Application.DTOs;
using Grid.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Grid.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RunsController : ControllerBase
    {
        private readonly IRunService _runService;

        public RunsController(IRunService runService)
        {
            _runService = runService;
        }

        [HttpPost]
        public async Task<ActionResult<CreateRunDTO>> Create([FromBody] CreateRunDTO createRunDTO, CancellationToken cancellationToken)
        {
            var createdRun = await _runService.CreateRunAsync(createRunDTO, cancellationToken);
            return Created(string.Empty, createdRun);
        }
    }
}
