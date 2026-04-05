using PoulinaWorkflow.Application.DTOs;
using PoulinaWorkflow.Application.Interfaces;
using PoulinaWorkflow.Domain.Enums;
using PoulinaWorkflow.Domain.Interfaces;

namespace PoulinaWorkflow.Application.Services
{
    public class DashboardAppService : IDashboardService
    {
        private readonly IDashboardRepository _repo;

        public DashboardAppService(IDashboardRepository repo)
        {
            _repo = repo;
        }

        public async Task<DashboardStatsDto> GetStatsAsync()
        {
            var totalWorkflows = await _repo.GetTotalWorkflowsAsync();
            var activeWorkflows = await _repo.GetActiveWorkflowsAsync();
            var totalExec = await _repo.GetTotalExecutionsAsync();
            var successExec = await _repo.GetExecutionsByStatusAsync(ExecutionStatus.Completed);
            var failedExec = await _repo.GetExecutionsByStatusAsync(ExecutionStatus.Failed);
            var runningExec = await _repo.GetExecutionsByStatusAsync(ExecutionStatus.Running);
            var avgDuration = await _repo.GetAverageDurationAsync();

            var sevenDaysAgo = DateTime.UtcNow.AddDays(-7);
            var recentExecs = await _repo.GetRecentExecutionsAsync(sevenDaysAgo);

            var trend = Enumerable.Range(0, 7)
                .Select(i => DateTime.UtcNow.Date.AddDays(-6 + i))
                .Select(date => new ExecutionTrendDto
                {
                    Date = date.ToString("MMM dd"),
                    Success = recentExecs.Count(e => e.StartedAt?.Date == date && e.Status == ExecutionStatus.Completed),
                    Failed = recentExecs.Count(e => e.StartedAt?.Date == date && e.Status == ExecutionStatus.Failed),
                    Total = recentExecs.Count(e => e.StartedAt?.Date == date)
                }).ToList();

            var latestExecs = await _repo.GetLatestExecutionsAsync(10);
            var recentList = latestExecs.Select(e => new RecentExecutionDto
            {
                Id = e.Id,
                WorkflowName = e.Workflow?.Name ?? "",
                Status = e.Status.ToString(),
                TriggerType = e.TriggerType,
                StartedAt = e.StartedAt,
                DurationMs = e.DurationMs
            }).ToList();

            var topWfs = await _repo.GetTopWorkflowsAsync(5);
            var topWorkflows = topWfs.Select(w => new TopWorkflowDto
            {
                Id = w.Id,
                Name = w.Name,
                ExecutionCount = w.Executions?.Count ?? 0,
                SuccessRate = w.Executions != null && w.Executions.Count > 0
                    ? Math.Round(100.0 * w.Executions.Count(e => e.Status == ExecutionStatus.Completed) / w.Executions.Count, 1) : 0
            }).ToList();

            return new DashboardStatsDto
            {
                TotalWorkflows = totalWorkflows,
                ActiveWorkflows = activeWorkflows,
                TotalExecutions = totalExec,
                SuccessfulExecutions = successExec,
                FailedExecutions = failedExec,
                RunningExecutions = runningExec,
                SuccessRate = totalExec > 0 ? Math.Round(100.0 * successExec / totalExec, 1) : 0,
                AvgDurationMs = Math.Round(avgDuration, 0),
                RecentTrend = trend,
                RecentExecutions = recentList,
                TopWorkflows = topWorkflows
            };
        }

        public async Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(int page, int pageSize)
        {
            var (items, totalCount) = await _repo.GetAuditLogsAsync(page, pageSize);

            return new PagedResult<AuditLogDto>
            {
                Items = items.Select(a => new AuditLogDto
                {
                    Id = a.Id,
                    UserName = a.User?.FullName,
                    Action = a.Action,
                    EntityType = a.EntityType,
                    EntityId = a.EntityId,
                    Details = a.Details,
                    Timestamp = a.Timestamp
                }).ToList(),
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }
    }
}
