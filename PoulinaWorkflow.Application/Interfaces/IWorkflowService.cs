using PoulinaWorkflow.Application.DTOs;

namespace PoulinaWorkflow.Application.Interfaces
{
    public interface IWorkflowService
    {
        Task<List<WorkflowListItemDto>> GetAllAsync(string? search = null, string? category = null, bool? isActive = null);
        Task<WorkflowDto?> GetByIdAsync(Guid id);
        Task<WorkflowDto> CreateAsync(CreateWorkflowRequest request);
        Task<WorkflowDto?> UpdateAsync(Guid id, UpdateWorkflowRequest request);
        Task<bool> DeleteAsync(Guid id);
        Task<WorkflowDto?> DuplicateAsync(Guid id);
        Task<object?> ToggleAsync(Guid id);
        Task<List<string>> GetCategoriesAsync();
    }
}
