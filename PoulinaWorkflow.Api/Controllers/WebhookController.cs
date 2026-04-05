using Microsoft.AspNetCore.Mvc;
using PoulinaWorkflow.Application.Interfaces;

namespace PoulinaWorkflow.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class WebhookController : ControllerBase
    {
        private readonly IWorkflowService _workflowService;
        private readonly IWorkflowEngine _engine;
        private readonly ILogger<WebhookController> _logger;

        public WebhookController(IWorkflowService workflowService, IWorkflowEngine engine, ILogger<WebhookController> logger)
        {
            _workflowService = workflowService;
            _engine = engine;
            _logger = logger;
        }

        [HttpPost("{workflowId}")]
        public async Task<IActionResult> HandleWebhook(Guid workflowId)
        {
            var workflow = await _workflowService.GetByIdAsync(workflowId);
            if (workflow == null) return NotFound(new { error = "Workflow not found" });
            if (!workflow.IsActive) return BadRequest(new { error = "Workflow is not active" });

            string body;
            using (var reader = new StreamReader(Request.Body))
            {
                body = await reader.ReadToEndAsync();
            }

            var headers = Request.Headers.ToDictionary(h => h.Key, h => h.Value.ToString());
            var triggerData = System.Text.Json.JsonSerializer.Serialize(new
            {
                body,
                headers,
                method = Request.Method,
                timestamp = DateTime.UtcNow
            });

            _logger.LogInformation("Webhook received for workflow {WorkflowId}", workflowId);

            _ = Task.Run(async () =>
            {
                try
                {
                    await _engine.ExecuteWorkflowAsync(workflowId, triggerData, "Webhook");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Webhook execution failed for workflow {WorkflowId}", workflowId);
                }
            });

            return Accepted(new { message = "Webhook received, execution started", workflowId });
        }

        [HttpGet("{workflowId}")]
        public async Task<IActionResult> HandleWebhookGet(Guid workflowId)
        {
            return await HandleWebhook(workflowId);
        }
    }
}
