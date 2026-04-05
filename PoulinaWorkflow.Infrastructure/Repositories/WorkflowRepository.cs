using Microsoft.EntityFrameworkCore;
using PoulinaWorkflow.Domain.Entities;
using PoulinaWorkflow.Domain.Interfaces;
using PoulinaWorkflow.Infrastructure.Data;

namespace PoulinaWorkflow.Infrastructure.Repositories
{
    public class WorkflowRepository : IWorkflowRepository
    {
        private readonly AppDbContext _context;

        public WorkflowRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<Workflow>> GetAllAsync(string? search = null, string? category = null, bool? isActive = null)
        {
            var query = _context.Workflows
                .Include(w => w.CreatedBy)
                .Include(w => w.Executions)
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
                query = query.Where(w => w.Name.Contains(search) || (w.Description != null && w.Description.Contains(search)));

            if (!string.IsNullOrEmpty(category))
                query = query.Where(w => w.Category == category);

            if (isActive.HasValue)
                query = query.Where(w => w.IsActive == isActive.Value);

            return await query.OrderByDescending(w => w.UpdatedAt).ToListAsync();
        }

        public async Task<Workflow?> GetByIdAsync(Guid id)
        {
            return await _context.Workflows.FindAsync(id);
        }

        public async Task<Workflow?> GetByIdWithExecutionsAsync(Guid id)
        {
            return await _context.Workflows
                .Include(w => w.CreatedBy)
                .Include(w => w.Executions)
                .FirstOrDefaultAsync(w => w.Id == id);
        }

        public async Task<Workflow> AddAsync(Workflow workflow)
        {
            _context.Workflows.Add(workflow);
            await _context.SaveChangesAsync();
            return workflow;
        }

        public async Task UpdateAsync(Workflow workflow)
        {
            _context.Workflows.Update(workflow);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(Workflow workflow)
        {
            _context.Workflows.Remove(workflow);
            await _context.SaveChangesAsync();
        }

        public async Task<List<string>> GetCategoriesAsync()
        {
            return await _context.Workflows
                .Where(w => w.Category != null)
                .Select(w => w.Category!)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();
        }
    }
}
