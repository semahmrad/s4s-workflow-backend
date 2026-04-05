using PoulinaWorkflow.Application.DTOs;
using PoulinaWorkflow.Application.Interfaces;
using PoulinaWorkflow.Domain.Interfaces;

namespace PoulinaWorkflow.Application.Services
{
    public class UserAppService : IUserService
    {
        private readonly IUserRepository _repo;

        public UserAppService(IUserRepository repo)
        {
            _repo = repo;
        }

        public async Task<List<UserDto>> GetAllAsync()
        {
            var users = await _repo.GetAllAsync();
            return users.Select(u => new UserDto
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email,
                Role = u.Role,
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt,
                LastLoginAt = u.LastLoginAt
            }).ToList();
        }

        public async Task<UserDto?> UpdateAsync(Guid id, UpdateUserRequest request)
        {
            var user = await _repo.GetByIdAsync(id);
            if (user == null) return null;

            if (request.FullName != null) user.FullName = request.FullName;
            if (request.Role != null) user.Role = request.Role;
            if (request.IsActive.HasValue) user.IsActive = request.IsActive.Value;

            await _repo.UpdateAsync(user);

            return new UserDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role,
                IsActive = user.IsActive,
                CreatedAt = user.CreatedAt,
                LastLoginAt = user.LastLoginAt
            };
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var user = await _repo.GetByIdAsync(id);
            if (user == null) return false;
            await _repo.DeleteAsync(user);
            return true;
        }
    }
}
