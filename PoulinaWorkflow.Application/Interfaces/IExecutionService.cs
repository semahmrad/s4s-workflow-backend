using PoulinaWorkflow.Application.DTOs;

namespace PoulinaWorkflow.Application.Interfaces
{
    public interface IExecutionService
    {
        Task<PagedResult<ExecutionDto>> GetAllAsync(int page, int pageSize, string? status = null, Guid? workflowId = null);
        Task<ExecutionDto?> GetByIdAsync(Guid id);
        Task<ExecutionDto?> ExecuteAsync(Guid workflowId, ExecuteWorkflowRequest? request = null);
        Task<object?> CancelAsync(Guid id);
        Task<bool> DeleteAsync(Guid id);
    }
}
