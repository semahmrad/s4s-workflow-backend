using Microsoft.Extensions.DependencyInjection;
using PoulinaWorkflow.Application.DTOs;
using PoulinaWorkflow.Application.Interfaces;
using PoulinaWorkflow.Domain.Entities;
using PoulinaWorkflow.Domain.Enums;
using PoulinaWorkflow.Domain.Interfaces;

namespace PoulinaWorkflow.Application.Services
{
    public class ExecutionAppService : IExecutionService
    {
        private readonly IExecutionRepository _repo;
        private readonly IWorkflowRepository _workflowRepo;
        private readonly IServiceScopeFactory _scopeFactory;

        public ExecutionAppService(IExecutionRepository repo, IWorkflowRepository workflowRepo, IServiceScopeFactory scopeFactory)
        {
            _repo = repo;
            _workflowRepo = workflowRepo;
            _scopeFactory = scopeFactory;
        }

        public async Task<PagedResult<ExecutionDto>> GetAllAsync(int page, int pageSize, string? status = null, Guid? workflowId = null)
        {
            ExecutionStatus? statusEnum = null;
            if (!string.IsNullOrEmpty(status) && Enum.TryParse<ExecutionStatus>(status, true, out var s))
                statusEnum = s;

            var (items, totalCount) = await _repo.GetAllAsync(page, pageSize, statusEnum, workflowId);

            return new PagedResult<ExecutionDto>
            {
                Items = items.Select(e => MapToDto(e)).ToList(),
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }

        public async Task<ExecutionDto?> GetByIdAsync(Guid id)
        {
            var e = await _repo.GetByIdWithDetailsAsync(id);
            if (e == null) return null;

            var dto = MapToDto(e);
            dto.TriggerData = e.TriggerData;
            dto.OutputResults = e.OutputResults;
            dto.NodeExecutions = e.NodeExecutions?.OrderBy(n => n.StartedAt).Select(n => new NodeExecutionDto
            {
                Id = n.Id,
                NodeId = n.NodeId,
                NodeLabel = n.NodeLabel,
                NodeType = n.NodeType,
                Status = n.Status.ToString(),
                InputData = n.InputData,
                OutputData = n.OutputData,
                ErrorMessage = n.ErrorMessage,
                RetryCount = n.RetryCount,
                StartedAt = n.StartedAt,
                FinishedAt = n.FinishedAt,
                DurationMs = n.DurationMs
            }).ToList();

            return dto;
        }

        public async Task<ExecutionDto?> ExecuteAsync(Guid workflowId, ExecuteWorkflowRequest? request = null)
        {
            var workflow = await _workflowRepo.GetByIdAsync(workflowId);
            if (workflow == null) return null;

            // Execute synchronously — wait for the full execution to complete
            using var scope = _scopeFactory.CreateScope();
            var engine = scope.ServiceProvider.GetRequiredService<IWorkflowEngine>();
            var execution = await engine.ExecuteWorkflowAsync(workflowId, request?.TriggerData);

            // Reload with full details (node executions, output, etc.)
            var full = await _repo.GetByIdWithDetailsAsync(execution.Id);
            if (full == null) return MapToDto(execution);

            var dto = MapToDto(full);
            dto.TriggerData = full.TriggerData;
            dto.OutputResults = full.OutputResults;
            dto.NodeExecutions = full.NodeExecutions?.OrderBy(n => n.StartedAt).Select(n => new NodeExecutionDto
            {
                Id = n.Id,
                NodeId = n.NodeId,
                NodeLabel = n.NodeLabel,
                NodeType = n.NodeType,
                Status = n.Status.ToString(),
                InputData = n.InputData,
                OutputData = n.OutputData,
                ErrorMessage = n.ErrorMessage,
                RetryCount = n.RetryCount,
                StartedAt = n.StartedAt,
                FinishedAt = n.FinishedAt,
                DurationMs = n.DurationMs
            }).ToList();

            return dto;
        }

        public async Task<object?> CancelAsync(Guid id)
        {
            var execution = await _repo.GetByIdAsync(id);
            if (execution == null) return null;

            if (execution.Status == ExecutionStatus.Running || execution.Status == ExecutionStatus.Pending)
            {
                execution.Status = ExecutionStatus.Cancelled;
                execution.FinishedAt = DateTime.UtcNow;
                await _repo.UpdateAsync(execution);
            }

            return new { status = execution.Status.ToString() };
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var execution = await _repo.GetByIdWithDetailsAsync(id);
            if (execution == null) return false;
            await _repo.DeleteAsync(execution);
            return true;
        }

        private static ExecutionDto MapToDto(WorkflowExecution e) => new()
        {
            Id = e.Id,
            WorkflowId = e.WorkflowId,
            WorkflowName = e.Workflow?.Name ?? "",
            TriggerType = e.TriggerType,
            Status = e.Status.ToString(),
            StartedAt = e.StartedAt,
            FinishedAt = e.FinishedAt,
            DurationMs = e.DurationMs,
            NodesExecuted = e.NodesExecuted,
            NodesFailed = e.NodesFailed,
            ErrorLog = e.ErrorLog,
            TriggeredByName = e.TriggeredBy?.FullName
        };
    }
}
