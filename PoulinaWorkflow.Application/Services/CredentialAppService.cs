using PoulinaWorkflow.Application.DTOs;
using PoulinaWorkflow.Application.Interfaces;
using PoulinaWorkflow.Domain.Entities;
using PoulinaWorkflow.Domain.Interfaces;

namespace PoulinaWorkflow.Application.Services
{
    public class CredentialAppService : ICredentialService
    {
        private readonly ICredentialRepository _repo;
        private readonly ICredentialEncryptionService _encryption;

        public CredentialAppService(ICredentialRepository repo, ICredentialEncryptionService encryption)
        {
            _repo = repo;
            _encryption = encryption;
        }

        public async Task<List<CredentialDto>> GetAllAsync()
        {
            var items = await _repo.GetAllAsync();
            return items.Select(c => MapToDto(c)).ToList();
        }

        public async Task<CredentialDto?> GetByIdAsync(Guid id)
        {
            var c = await _repo.GetByIdAsync(id);
            return c == null ? null : MapToDto(c);
        }

        public async Task<CredentialDto> CreateAsync(CreateCredentialRequest request)
        {
            var credential = new Credential
            {
                Name = request.Name,
                Type = request.Type,
                EncryptedData = _encryption.Encrypt(request.Data)
            };

            await _repo.AddAsync(credential);
            return MapToDto(credential);
        }

        public async Task<CredentialDto?> UpdateAsync(Guid id, UpdateCredentialRequest request)
        {
            var credential = await _repo.GetByIdAsync(id);
            if (credential == null) return null;

            if (request.Name != null) credential.Name = request.Name;
            if (request.Data != null) credential.EncryptedData = _encryption.Encrypt(request.Data);
            credential.UpdatedAt = DateTime.UtcNow;

            await _repo.UpdateAsync(credential);
            return MapToDto(credential);
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var credential = await _repo.GetByIdAsync(id);
            if (credential == null) return false;
            await _repo.DeleteAsync(credential);
            return true;
        }

        private static CredentialDto MapToDto(Credential c) => new()
        {
            Id = c.Id,
            Name = c.Name,
            Type = c.Type,
            CreatedAt = c.CreatedAt,
            UpdatedAt = c.UpdatedAt
        };
    }
}
