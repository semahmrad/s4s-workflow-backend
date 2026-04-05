using Microsoft.EntityFrameworkCore;
using PoulinaWorkflow.Domain.Entities;
using PoulinaWorkflow.Domain.Interfaces;
using PoulinaWorkflow.Infrastructure.Data;

namespace PoulinaWorkflow.Infrastructure.Repositories
{
    public class CredentialRepository : ICredentialRepository
    {
        private readonly AppDbContext _context;

        public CredentialRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<Credential>> GetAllAsync()
        {
            return await _context.Credentials
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();
        }

        public async Task<Credential?> GetByIdAsync(Guid id)
        {
            return await _context.Credentials.FindAsync(id);
        }

        public async Task<Credential> AddAsync(Credential credential)
        {
            _context.Credentials.Add(credential);
            await _context.SaveChangesAsync();
            return credential;
        }

        public async Task UpdateAsync(Credential credential)
        {
            _context.Credentials.Update(credential);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(Credential credential)
        {
            _context.Credentials.Remove(credential);
            await _context.SaveChangesAsync();
        }
    }
}
