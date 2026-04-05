using Microsoft.EntityFrameworkCore;
using PoulinaWorkflow.Domain.Entities;
using PoulinaWorkflow.Domain.Interfaces;
using PoulinaWorkflow.Infrastructure.Data;

namespace PoulinaWorkflow.Infrastructure.Repositories
{
    public class ScheduleRepository : IScheduleRepository
    {
        private readonly AppDbContext _context;

        public ScheduleRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<WorkflowSchedule>> GetDueSchedulesAsync(DateTime now)
        {
            return await _context.WorkflowSchedules
                .Where(s => s.IsActive && s.NextRunAt != null && s.NextRunAt <= now)
                .Include(s => s.Workflow)
                .ToListAsync();
        }

        public async Task UpdateAsync(WorkflowSchedule schedule)
        {
            _context.WorkflowSchedules.Update(schedule);
            await _context.SaveChangesAsync();
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
