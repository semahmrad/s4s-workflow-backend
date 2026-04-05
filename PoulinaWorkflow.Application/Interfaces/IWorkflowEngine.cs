using PoulinaWorkflow.Domain.Entities;

namespace PoulinaWorkflow.Application.Interfaces
{
    public interface IWorkflowEngine
    {
        Task<WorkflowExecution> ExecuteWorkflowAsync(Guid workflowId, string? triggerData = null, string triggerType = "Manual", Guid? triggeredById = null);
    }
}
