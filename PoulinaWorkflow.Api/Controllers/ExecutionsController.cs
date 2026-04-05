using Microsoft.AspNetCore.Mvc;
using PoulinaWorkflow.Application.DTOs;
using PoulinaWorkflow.Application.Interfaces;

namespace PoulinaWorkflow.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ExecutionsController : ControllerBase
    {
        private readonly IExecutionService _executionService;

        public ExecutionsController(IExecutionService executionService)
        {
            _executionService = executionService;
        }

        [HttpGet]
        public async Task<ActionResult<PagedResult<ExecutionDto>>> GetExecutions(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string? status = null,
            [FromQuery] Guid? workflowId = null)
        {
            var result = await _executionService.GetAllAsync(page, pageSize, status, workflowId);
            return Ok(result);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<ExecutionDto>> GetExecution(Guid id)
        {
            var dto = await _executionService.GetByIdAsync(id);
            if (dto == null) return NotFound();
            return Ok(dto);
        }

        [HttpPost("{workflowId}/execute")]
        public async Task<ActionResult<ExecutionDto>> Execute(Guid workflowId, [FromBody] ExecuteWorkflowRequest? request = null)
        {
            var dto = await _executionService.ExecuteAsync(workflowId, request);
            if (dto == null) return NotFound(new { error = "Workflow not found" });
            return Ok(dto);
        }

        [HttpPost("{id}/cancel")]
        public async Task<IActionResult> Cancel(Guid id)
        {
            var result = await _executionService.CancelAsync(id);
            if (result == null) return NotFound();
            return Ok(result);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            var deleted = await _executionService.DeleteAsync(id);
            if (!deleted) return NotFound();
            return NoContent();
        }
    }
}
