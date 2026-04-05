using Microsoft.AspNetCore.SignalR;
using PoulinaWorkflow.Domain.Interfaces;

namespace PoulinaWorkflow.Api.Hubs
{
    public class WorkflowHub : Hub
    {
        public async Task JoinWorkflow(string workflowId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"workflow-{workflowId}");
        }

        public async Task LeaveWorkflow(string workflowId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"workflow-{workflowId}");
        }

        public async Task JoinExecution(string executionId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"execution-{executionId}");
        }

        public async Task LeaveExecution(string executionId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"execution-{executionId}");
        }
    }

    public class SignalRWorkflowHubNotifier : IWorkflowHubNotifier
    {
        private readonly IHubContext<WorkflowHub> _hubContext;
        private readonly ILogger<SignalRWorkflowHubNotifier> _logger;

        public SignalRWorkflowHubNotifier(IHubContext<WorkflowHub> hubContext, ILogger<SignalRWorkflowHubNotifier> logger)
        {
            _hubContext = hubContext;
            _logger = logger;
        }

        public async Task BroadcastExecutionUpdate(Guid executionId, string status, string message, Guid? workflowId = null)
        {
            try
            {
                var payload = new
                {
                    executionId,
                    workflowId,
                    status,
                    message,
                    timestamp = DateTime.UtcNow
                };

                // Send to all clients and also to workflow-specific group
                await _hubContext.Clients.All.SendAsync("ExecutionUpdate", payload);
                if (workflowId.HasValue)
                {
                    await _hubContext.Clients.Group($"workflow-{workflowId}").SendAsync("WorkflowExecutionUpdate", payload);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to broadcast execution status");
            }
        }
    }
}
