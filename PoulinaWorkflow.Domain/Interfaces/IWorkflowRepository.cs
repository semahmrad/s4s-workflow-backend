using PoulinaWorkflow.Domain.Entities;

namespace PoulinaWorkflow.Domain.Interfaces
{
    public interface IWorkflowRepository
    {
        Task<List<Workflow>> GetAllAsync(string? search = null, string? category = null, bool? isActive = null);
        Task<Workflow?> GetByIdAsync(Guid id);
        Task<Workflow?> GetByIdWithExecutionsAsync(Guid id);
        Task<Workflow> AddAsync(Workflow workflow);
        Task UpdateAsync(Workflow workflow);
        Task DeleteAsync(Workflow workflow);
        Task<List<string>> GetCategoriesAsync();
    }
}
