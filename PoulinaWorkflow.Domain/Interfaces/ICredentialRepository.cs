using PoulinaWorkflow.Domain.Entities;

namespace PoulinaWorkflow.Domain.Interfaces
{
    public interface ICredentialRepository
    {
        Task<List<Credential>> GetAllAsync();
        Task<Credential?> GetByIdAsync(Guid id);
        Task<Credential> AddAsync(Credential credential);
        Task UpdateAsync(Credential credential);
        Task DeleteAsync(Credential credential);
    }
}
