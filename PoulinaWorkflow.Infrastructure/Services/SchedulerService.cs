using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PoulinaWorkflow.Application.Interfaces;
using PoulinaWorkflow.Domain.Interfaces;

namespace PoulinaWorkflow.Infrastructure.Services
{
    public class SchedulerService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<SchedulerService> _logger;

        public SchedulerService(IServiceProvider serviceProvider, ILogger<SchedulerService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Workflow Scheduler started");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await CheckAndRunSchedules(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Scheduler iteration failed");
                }

                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
            }
        }

        private async Task CheckAndRunSchedules(CancellationToken ct)
        {
            using var scope = _serviceProvider.CreateScope();
            var scheduleRepo = scope.ServiceProvider.GetRequiredService<IScheduleRepository>();
            var engine = scope.ServiceProvider.GetRequiredService<IWorkflowEngine>();

            var now = DateTime.UtcNow;
            var dueSchedules = await scheduleRepo.GetDueSchedulesAsync(now);

            foreach (var schedule in dueSchedules)
            {
                try
                {
                    _logger.LogInformation("Running scheduled workflow {WorkflowId}", schedule.WorkflowId);

                    _ = Task.Run(async () =>
                    {
                        using var innerScope = _serviceProvider.CreateScope();
                        var innerEngine = innerScope.ServiceProvider.GetRequiredService<IWorkflowEngine>();
                        await innerEngine.ExecuteWorkflowAsync(schedule.WorkflowId, null, "Scheduled");
                    }, ct);

                    schedule.LastRunAt = now;
                    schedule.NextRunAt = GetNextOccurrence(schedule.CronExpression, now);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to run scheduled workflow {WorkflowId}", schedule.WorkflowId);
                }
            }

            await scheduleRepo.SaveChangesAsync();
        }

        public static DateTime? GetNextOccurrence(string cron, DateTime from)
        {
            try
            {
                var parts = cron.Trim().Split(' ');
                if (parts.Length < 5) return from.AddHours(1);

                var minute = parts[0];
                var hour = parts[1];

                if (minute.StartsWith("*/"))
                {
                    var interval = int.Parse(minute[2..]);
                    return from.AddMinutes(interval);
                }

                if (minute == "0" && hour == "*")
                    return from.AddHours(1);

                if (minute == "0" && hour == "0")
                    return from.Date.AddDays(1);

                if (int.TryParse(minute, out var m) && int.TryParse(hour, out var h))
                {
                    var next = from.Date.AddHours(h).AddMinutes(m);
                    return next <= from ? next.AddDays(1) : next;
                }

                return from.AddHours(1);
            }
            catch
            {
                return from.AddHours(1);
            }
        }
    }
}
