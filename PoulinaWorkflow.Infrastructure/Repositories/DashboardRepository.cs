using Microsoft.EntityFrameworkCore;
using PoulinaWorkflow.Domain.Entities;
using PoulinaWorkflow.Domain.Enums;
using PoulinaWorkflow.Domain.Interfaces;
using PoulinaWorkflow.Infrastructure.Data;

namespace PoulinaWorkflow.Infrastructure.Repositories
{
    public class DashboardRepository : IDashboardRepository
    {
        private readonly AppDbContext _context;

        public DashboardRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<int> GetTotalWorkflowsAsync()
            => await _context.Workflows.CountAsync();

        public async Task<int> GetActiveWorkflowsAsync()
            => await _context.Workflows.CountAsync(w => w.IsActive);

        public async Task<int> GetTotalExecutionsAsync()
            => await _context.WorkflowExecutions.CountAsync();

        public async Task<int> GetExecutionsByStatusAsync(ExecutionStatus status)
            => await _context.WorkflowExecutions.CountAsync(e => e.Status == status);

        public async Task<double> GetAverageDurationAsync()
        {
            var hasAny = await _context.WorkflowExecutions.AnyAsync(e => e.DurationMs.HasValue);
            if (!hasAny) return 0;
            return await _context.WorkflowExecutions
                .Where(e => e.DurationMs.HasValue)
                .AverageAsync(e => (double?)e.DurationMs) ?? 0;
        }

        public async Task<List<WorkflowExecution>> GetRecentExecutionsAsync(DateTime since)
        {
            return await _context.WorkflowExecutions
                .Where(e => e.StartedAt >= since)
                .ToListAsync();
        }

        public async Task<List<WorkflowExecution>> GetLatestExecutionsAsync(int count)
        {
            return await _context.WorkflowExecutions
                .Include(e => e.Workflow)
                .OrderByDescending(e => e.StartedAt)
                .Take(count)
                .ToListAsync();
        }

        public async Task<List<Workflow>> GetTopWorkflowsAsync(int count)
        {
            return await _context.Workflows
                .Include(w => w.Executions)
                .OrderByDescending(w => w.Executions!.Count)
                .Take(count)
                .ToListAsync();
        }

        public async Task<(List<AuditLog> Items, int TotalCount)> GetAuditLogsAsync(int page, int pageSize)
        {
            var query = _context.AuditLogs.Include(a => a.User).AsQueryable();
            var total = await query.CountAsync();
            var items = await query
                .OrderByDescending(a => a.Timestamp)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return (items, total);
        }
    }
}
