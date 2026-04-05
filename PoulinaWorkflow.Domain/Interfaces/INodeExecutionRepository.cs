namespace PoulinaWorkflow.Domain.Interfaces
{
    public interface INodeExecutionRepository
    {
        Task<Domain.Entities.NodeExecution> AddAsync(Domain.Entities.NodeExecution nodeExecution);
        Task UpdateAsync(Domain.Entities.NodeExecution nodeExecution);
        Task SaveChangesAsync();
    }
}
