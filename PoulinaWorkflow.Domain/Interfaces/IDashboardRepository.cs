using PoulinaWorkflow.Domain.Entities;

namespace PoulinaWorkflow.Domain.Interfaces
{
    public interface IDashboardRepository
    {
        Task<int> GetTotalWorkflowsAsync();
        Task<int> GetActiveWorkflowsAsync();
        Task<int> GetTotalExecutionsAsync();
        Task<int> GetExecutionsByStatusAsync(Enums.ExecutionStatus status);
        Task<double> GetAverageDurationAsync();
        Task<List<WorkflowExecution>> GetRecentExecutionsAsync(DateTime since);
        Task<List<WorkflowExecution>> GetLatestExecutionsAsync(int count);
        Task<List<Workflow>> GetTopWorkflowsAsync(int count);
        Task<(List<AuditLog> Items, int TotalCount)> GetAuditLogsAsync(int page, int pageSize);
    }
}
