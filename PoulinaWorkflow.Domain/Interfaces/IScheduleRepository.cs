using PoulinaWorkflow.Domain.Entities;

namespace PoulinaWorkflow.Domain.Interfaces
{
    public interface IScheduleRepository
    {
        Task<List<WorkflowSchedule>> GetDueSchedulesAsync(DateTime now);
        Task UpdateAsync(WorkflowSchedule schedule);
        Task SaveChangesAsync();
    }
}
