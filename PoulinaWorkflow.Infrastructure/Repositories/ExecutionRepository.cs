using Microsoft.EntityFrameworkCore;
using PoulinaWorkflow.Domain.Entities;
using PoulinaWorkflow.Domain.Enums;
using PoulinaWorkflow.Domain.Interfaces;
using PoulinaWorkflow.Infrastructure.Data;

namespace PoulinaWorkflow.Infrastructure.Repositories
{
    public class ExecutionRepository : IExecutionRepository
    {
        private readonly AppDbContext _context;

        public ExecutionRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<(List<WorkflowExecution> Items, int TotalCount)> GetAllAsync(int page, int pageSize, ExecutionStatus? status = null, Guid? workflowId = null)
        {
            var query = _context.WorkflowExecutions
                .Include(e => e.Workflow)
                .Include(e => e.TriggeredBy)
                .AsQueryable();

            if (status.HasValue)
                query = query.Where(e => e.Status == status.Value);

            if (workflowId.HasValue)
                query = query.Where(e => e.WorkflowId == workflowId.Value);

            var total = await query.CountAsync();
            var items = await query
                .OrderByDescending(e => e.StartedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, total);
        }

        public async Task<WorkflowExecution?> GetByIdAsync(Guid id)
        {
            return await _context.WorkflowExecutions.FindAsync(id);
        }

        public async Task<WorkflowExecution?> GetByIdWithDetailsAsync(Guid id)
        {
            return await _context.WorkflowExecutions
                .Include(e => e.Workflow)
                .Include(e => e.TriggeredBy)
                .Include(e => e.NodeExecutions)
                .FirstOrDefaultAsync(e => e.Id == id);
        }

        public async Task<WorkflowExecution> AddAsync(WorkflowExecution execution)
        {
            _context.WorkflowExecutions.Add(execution);
            await _context.SaveChangesAsync();
            return execution;
        }

        public async Task UpdateAsync(WorkflowExecution execution)
        {
            _context.WorkflowExecutions.Update(execution);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(WorkflowExecution execution)
        {
            _context.WorkflowExecutions.Remove(execution);
            await _context.SaveChangesAsync();
        }
    }
}
