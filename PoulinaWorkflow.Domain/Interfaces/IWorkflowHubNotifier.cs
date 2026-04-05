namespace PoulinaWorkflow.Domain.Interfaces
{
    public interface IWorkflowHubNotifier
    {
        Task BroadcastExecutionUpdate(Guid executionId, string status, string message, Guid? workflowId = null);
    }
}
