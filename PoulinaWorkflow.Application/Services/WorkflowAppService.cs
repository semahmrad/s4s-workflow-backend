using System.Text.Json;
using PoulinaWorkflow.Application.DTOs;
using PoulinaWorkflow.Application.Interfaces;
using PoulinaWorkflow.Domain.Entities;
using PoulinaWorkflow.Domain.Enums;
using PoulinaWorkflow.Domain.Interfaces;

namespace PoulinaWorkflow.Application.Services
{
    public class WorkflowAppService : IWorkflowService
    {
        private readonly IWorkflowRepository _repo;

        public WorkflowAppService(IWorkflowRepository repo)
        {
            _repo = repo;
        }

        public async Task<List<WorkflowListItemDto>> GetAllAsync(string? search = null, string? category = null, bool? isActive = null)
        {
            var workflows = await _repo.GetAllAsync(search, category, isActive);

            return workflows.Select(w => new WorkflowListItemDto
            {
                Id = w.Id,
                Name = w.Name,
                Description = w.Description,
                Category = w.Category,
                Tags = w.Tags,
                IsActive = w.IsActive,
                Version = w.Version,
                NodeCount = CountNodes(w.Nodes),
                CreatedByName = w.CreatedBy?.FullName,
                CreatedAt = w.CreatedAt,
                UpdatedAt = w.UpdatedAt,
                TotalExecutions = w.Executions?.Count ?? 0,
                LastExecutionStatus = w.Executions?.OrderByDescending(e => e.StartedAt).FirstOrDefault()?.Status.ToString(),
                LastExecutionAt = w.Executions?.OrderByDescending(e => e.StartedAt).FirstOrDefault()?.StartedAt
            }).ToList();
        }

        public async Task<WorkflowDto?> GetByIdAsync(Guid id)
        {
            var w = await _repo.GetByIdWithExecutionsAsync(id);
            if (w == null) return null;

            return new WorkflowDto
            {
                Id = w.Id,
                Name = w.Name,
                Description = w.Description,
                Category = w.Category,
                Tags = w.Tags,
                IsActive = w.IsActive,
                Version = w.Version,
                Nodes = w.Nodes,
                Connections = w.Connections,
                CreatedByName = w.CreatedBy?.FullName,
                CreatedAt = w.CreatedAt,
                UpdatedAt = w.UpdatedAt,
                TotalExecutions = w.Executions?.Count ?? 0,
                SuccessfulExecutions = w.Executions?.Count(e => e.Status == ExecutionStatus.Completed) ?? 0,
                FailedExecutions = w.Executions?.Count(e => e.Status == ExecutionStatus.Failed) ?? 0
            };
        }

        public async Task<WorkflowDto> CreateAsync(CreateWorkflowRequest request)
        {
            var workflow = new Workflow
            {
                Name = request.Name,
                Description = request.Description,
                Category = request.Category,
                Tags = request.Tags,
                Nodes = request.Nodes,
                Connections = request.Connections
            };

            await _repo.AddAsync(workflow);

            return new WorkflowDto
            {
                Id = workflow.Id,
                Name = workflow.Name,
                Description = workflow.Description,
                Category = workflow.Category,
                Tags = workflow.Tags,
                IsActive = workflow.IsActive,
                Version = workflow.Version,
                Nodes = workflow.Nodes,
                Connections = workflow.Connections,
                CreatedAt = workflow.CreatedAt,
                UpdatedAt = workflow.UpdatedAt
            };
        }

        public async Task<WorkflowDto?> UpdateAsync(Guid id, UpdateWorkflowRequest request)
        {
            var workflow = await _repo.GetByIdAsync(id);
            if (workflow == null) return null;

            if (request.Name != null) workflow.Name = request.Name;
            if (request.Description != null) workflow.Description = request.Description;
            if (request.Category != null) workflow.Category = request.Category;
            if (request.Tags != null) workflow.Tags = request.Tags;
            if (request.IsActive.HasValue) workflow.IsActive = request.IsActive.Value;
            if (request.Nodes != null) workflow.Nodes = request.Nodes;
            if (request.Connections != null) workflow.Connections = request.Connections;

            workflow.UpdatedAt = DateTime.UtcNow;
            workflow.Version++;

            await _repo.UpdateAsync(workflow);

            return new WorkflowDto
            {
                Id = workflow.Id,
                Name = workflow.Name,
                Description = workflow.Description,
                Category = workflow.Category,
                Tags = workflow.Tags,
                IsActive = workflow.IsActive,
                Version = workflow.Version,
                Nodes = workflow.Nodes,
                Connections = workflow.Connections,
                CreatedAt = workflow.CreatedAt,
                UpdatedAt = workflow.UpdatedAt
            };
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var workflow = await _repo.GetByIdAsync(id);
            if (workflow == null) return false;
            await _repo.DeleteAsync(workflow);
            return true;
        }

        public async Task<WorkflowDto?> DuplicateAsync(Guid id)
        {
            var original = await _repo.GetByIdAsync(id);
            if (original == null) return null;

            var copy = new Workflow
            {
                Name = $"{original.Name} (Copy)",
                Description = original.Description,
                Category = original.Category,
                Tags = original.Tags,
                Nodes = original.Nodes,
                Connections = original.Connections,
                IsActive = false
            };

            await _repo.AddAsync(copy);

            return new WorkflowDto
            {
                Id = copy.Id,
                Name = copy.Name,
                Description = copy.Description,
                Category = copy.Category,
                Tags = copy.Tags,
                IsActive = copy.IsActive,
                Version = copy.Version,
                Nodes = copy.Nodes,
                Connections = copy.Connections,
                CreatedAt = copy.CreatedAt,
                UpdatedAt = copy.UpdatedAt
            };
        }

        public async Task<object?> ToggleAsync(Guid id)
        {
            var workflow = await _repo.GetByIdAsync(id);
            if (workflow == null) return null;

            workflow.IsActive = !workflow.IsActive;
            workflow.UpdatedAt = DateTime.UtcNow;
            await _repo.UpdateAsync(workflow);

            return new { id = workflow.Id, isActive = workflow.IsActive };
        }

        public async Task<List<string>> GetCategoriesAsync()
        {
            return await _repo.GetCategoriesAsync();
        }

        private static int CountNodes(string? nodesJson)
        {
            if (string.IsNullOrEmpty(nodesJson)) return 0;
            try
            {
                using var doc = JsonDocument.Parse(nodesJson);
                return doc.RootElement.GetArrayLength();
            }
            catch { return 0; }
        }
    }
}
