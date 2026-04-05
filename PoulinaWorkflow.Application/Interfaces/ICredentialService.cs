using PoulinaWorkflow.Application.DTOs;

namespace PoulinaWorkflow.Application.Interfaces
{
    public interface ICredentialService
    {
        Task<List<CredentialDto>> GetAllAsync();
        Task<CredentialDto?> GetByIdAsync(Guid id);
        Task<CredentialDto> CreateAsync(CreateCredentialRequest request);
        Task<CredentialDto?> UpdateAsync(Guid id, UpdateCredentialRequest request);
        Task<bool> DeleteAsync(Guid id);
    }
}
