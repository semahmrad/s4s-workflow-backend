using Microsoft.AspNetCore.Mvc;
using PoulinaWorkflow.Application.DTOs;
using PoulinaWorkflow.Application.Interfaces;

namespace PoulinaWorkflow.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class WorkflowsController : ControllerBase
    {
        private readonly IWorkflowService _workflowService;

        public WorkflowsController(IWorkflowService workflowService)
        {
            _workflowService = workflowService;
        }

        [HttpGet]
        public async Task<ActionResult<List<WorkflowListItemDto>>> GetWorkflows(
            [FromQuery] string? search = null,
            [FromQuery] string? category = null,
            [FromQuery] bool? isActive = null)
        {
            var items = await _workflowService.GetAllAsync(search, category, isActive);
            return Ok(items);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<WorkflowDto>> GetWorkflow(Guid id)
        {
            var dto = await _workflowService.GetByIdAsync(id);
            if (dto == null) return NotFound();
            return Ok(dto);
        }

        [HttpPost]
        public async Task<ActionResult<WorkflowDto>> CreateWorkflow(CreateWorkflowRequest request)
        {
            var dto = await _workflowService.CreateAsync(request);
            return CreatedAtAction(nameof(GetWorkflow), new { id = dto.Id }, dto);
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<WorkflowDto>> UpdateWorkflow(Guid id, UpdateWorkflowRequest request)
        {
            var dto = await _workflowService.UpdateAsync(id, request);
            if (dto == null) return NotFound();
            return Ok(dto);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteWorkflow(Guid id)
        {
            var deleted = await _workflowService.DeleteAsync(id);
            if (!deleted) return NotFound();
            return NoContent();
        }

        [HttpPost("{id}/duplicate")]
        public async Task<ActionResult<WorkflowDto>> DuplicateWorkflow(Guid id)
        {
            var dto = await _workflowService.DuplicateAsync(id);
            if (dto == null) return NotFound();
            return CreatedAtAction(nameof(GetWorkflow), new { id = dto.Id }, dto);
        }

        [HttpPost("{id}/toggle")]
        public async Task<IActionResult> ToggleWorkflow(Guid id)
        {
            var result = await _workflowService.ToggleAsync(id);
            if (result == null) return NotFound();
            return Ok(result);
        }

        [HttpGet("categories")]
        public async Task<ActionResult<List<string>>> GetCategories()
        {
            var cats = await _workflowService.GetCategoriesAsync();
            return Ok(cats);
        }
    }
}
