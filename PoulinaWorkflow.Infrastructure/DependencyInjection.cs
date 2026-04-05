using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PoulinaWorkflow.Application.Interfaces;
using PoulinaWorkflow.Application.Services;
using PoulinaWorkflow.Domain.Interfaces;
using PoulinaWorkflow.Infrastructure.Data;
using PoulinaWorkflow.Infrastructure.Repositories;
using PoulinaWorkflow.Infrastructure.Services;

namespace PoulinaWorkflow.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
        {
            // ── Database ──
            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlServer(connectionString));

            // ── Repositories ──
            services.AddScoped<IWorkflowRepository, WorkflowRepository>();
            services.AddScoped<IExecutionRepository, ExecutionRepository>();
            services.AddScoped<ICredentialRepository, CredentialRepository>();
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IDashboardRepository, DashboardRepository>();
            services.AddScoped<IScheduleRepository, ScheduleRepository>();
            services.AddScoped<INodeExecutionRepository, NodeExecutionRepository>();

            // ── Infrastructure Services ──
            services.AddScoped<ICredentialEncryptionService, CredentialEncryptionService>();
            services.AddScoped<IWorkflowEngine, WorkflowEngine>();

            // ── Application Services ──
            services.AddScoped<IWorkflowService, WorkflowAppService>();
            services.AddScoped<IExecutionService, ExecutionAppService>();
            services.AddScoped<ICredentialService, CredentialAppService>();
            services.AddScoped<IDashboardService, DashboardAppService>();
            services.AddScoped<IUserService, UserAppService>();

            // ── Background Services ──
            services.AddHostedService<SchedulerService>();

            return services;
        }
    }
}
