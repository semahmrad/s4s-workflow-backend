using PoulinaWorkflow.Domain.Entities;
using PoulinaWorkflow.Domain.Enums;

namespace PoulinaWorkflow.Domain.Interfaces
{
    public interface IExecutionRepository
    {
        Task<(List<WorkflowExecution> Items, int TotalCount)> GetAllAsync(int page, int pageSize, ExecutionStatus? status = null, Guid? workflowId = null);
        Task<WorkflowExecution?> GetByIdAsync(Guid id);
        Task<WorkflowExecution?> GetByIdWithDetailsAsync(Guid id);
        Task<WorkflowExecution> AddAsync(WorkflowExecution execution);
        Task UpdateAsync(WorkflowExecution execution);
        Task DeleteAsync(WorkflowExecution execution);
    }
}
