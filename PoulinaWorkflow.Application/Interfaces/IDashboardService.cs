using PoulinaWorkflow.Application.DTOs;

namespace PoulinaWorkflow.Application.Interfaces
{
    public interface IDashboardService
    {
        Task<DashboardStatsDto> GetStatsAsync();
        Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(int page, int pageSize);
    }
}
