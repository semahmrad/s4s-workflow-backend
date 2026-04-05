using System.ComponentModel.DataAnnotations;

namespace PoulinaWorkflow.Application.DTOs
{
    // ── User ──
    public class UserDto
    {
        public Guid Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastLoginAt { get; set; }
    }

    public class UpdateUserRequest
    {
        [MaxLength(100)]
        public string? FullName { get; set; }
        [MaxLength(50)]
        public string? Role { get; set; }
        public bool? IsActive { get; set; }
    }

    // ── Workflow ──
    public class WorkflowDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Category { get; set; }
        public string? Tags { get; set; }
        public bool IsActive { get; set; }
        public int Version { get; set; }
        public string? Nodes { get; set; }
        public string? Connections { get; set; }
        public string? CreatedByName { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public int TotalExecutions { get; set; }
        public int SuccessfulExecutions { get; set; }
        public int FailedExecutions { get; set; }
    }

    public class WorkflowListItemDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Category { get; set; }
        public string? Tags { get; set; }
        public bool IsActive { get; set; }
        public int Version { get; set; }
        public int NodeCount { get; set; }
        public string? CreatedByName { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public int TotalExecutions { get; set; }
        public string? LastExecutionStatus { get; set; }
        public DateTime? LastExecutionAt { get; set; }
    }

    public class CreateWorkflowRequest
    {
        [Required, MaxLength(255)]
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Category { get; set; }
        public string? Tags { get; set; }
        public string? Nodes { get; set; }
        public string? Connections { get; set; }
    }

    public class UpdateWorkflowRequest
    {
        [MaxLength(255)]
        public string? Name { get; set; }
        public string? Description { get; set; }
        public string? Category { get; set; }
        public string? Tags { get; set; }
        public bool? IsActive { get; set; }
        public string? Nodes { get; set; }
        public string? Connections { get; set; }
    }

    public class PreviewHttpRequest
    {
        [Required]
        public string Url { get; set; } = string.Empty;
        public string Method { get; set; } = "GET";
        public string? Body { get; set; }
        public string? SampleInput { get; set; }
        public string? AuthType { get; set; }
        public string? BearerToken { get; set; }
        public string? ApiKeyName { get; set; }
        public string? ApiKeyValue { get; set; }
        public string? ApiKeyLocation { get; set; }
        public string? Headers { get; set; }
    }

    public class PreviewHttpResponse
    {
        public bool Success { get; set; }
        public int StatusCode { get; set; }
        public string ResponseBody { get; set; } = string.Empty;
        public List<string> Fields { get; set; } = new();
        public string? Error { get; set; }
    }

    public class TestEmailRequest
    {
        public string From { get; set; } = string.Empty;
        public string To { get; set; } = string.Empty;
        public string? Cc { get; set; }
        public string? Bcc { get; set; }
        public string Subject { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public string BodyType { get; set; } = "Text";
        public string SmtpHost { get; set; } = string.Empty;
        public int SmtpPort { get; set; } = 587;
        public string SmtpUsername { get; set; } = string.Empty;
        public string SmtpPassword { get; set; } = string.Empty;
        public bool UseSsl { get; set; } = true;
        public string? SampleInput { get; set; }
    }

    // ── Execution ──
    public class ExecutionDto
    {
        public Guid Id { get; set; }
        public Guid WorkflowId { get; set; }
        public string WorkflowName { get; set; } = string.Empty;
        public string TriggerType { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime? StartedAt { get; set; }
        public DateTime? FinishedAt { get; set; }
        public long? DurationMs { get; set; }
        public int NodesExecuted { get; set; }
        public int NodesFailed { get; set; }
        public string? TriggerData { get; set; }
        public string? OutputResults { get; set; }
        public string? ErrorLog { get; set; }
        public string? TriggeredByName { get; set; }
        public List<NodeExecutionDto>? NodeExecutions { get; set; }
    }

    public class NodeExecutionDto
    {
        public Guid Id { get; set; }
        public string NodeId { get; set; } = string.Empty;
        public string NodeLabel { get; set; } = string.Empty;
        public string NodeType { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string? InputData { get; set; }
        public string? OutputData { get; set; }
        public string? ErrorMessage { get; set; }
        public int RetryCount { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? FinishedAt { get; set; }
        public long? DurationMs { get; set; }
    }

    public class ExecuteWorkflowRequest
    {
        public string? TriggerData { get; set; }
    }

    // ── Credential ──
    public class CredentialDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class CreateCredentialRequest
    {
        [Required, MaxLength(255)]
        public string Name { get; set; } = string.Empty;
        [Required, MaxLength(50)]
        public string Type { get; set; } = string.Empty;
        [Required]
        public string Data { get; set; } = string.Empty;
    }

    public class UpdateCredentialRequest
    {
        [MaxLength(255)]
        public string? Name { get; set; }
        public string? Data { get; set; }
    }

    // ── Dashboard ──
    public class DashboardStatsDto
    {
        public int TotalWorkflows { get; set; }
        public int ActiveWorkflows { get; set; }
        public int TotalExecutions { get; set; }
        public int SuccessfulExecutions { get; set; }
        public int FailedExecutions { get; set; }
        public int RunningExecutions { get; set; }
        public double SuccessRate { get; set; }
        public double AvgDurationMs { get; set; }
        public List<ExecutionTrendDto> RecentTrend { get; set; } = new();
        public List<RecentExecutionDto> RecentExecutions { get; set; } = new();
        public List<TopWorkflowDto> TopWorkflows { get; set; } = new();
    }

    public class ExecutionTrendDto
    {
        public string Date { get; set; } = string.Empty;
        public int Success { get; set; }
        public int Failed { get; set; }
        public int Total { get; set; }
    }

    public class RecentExecutionDto
    {
        public Guid Id { get; set; }
        public string WorkflowName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string TriggerType { get; set; } = string.Empty;
        public DateTime? StartedAt { get; set; }
        public long? DurationMs { get; set; }
    }

    public class TopWorkflowDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int ExecutionCount { get; set; }
        public double SuccessRate { get; set; }
    }

    // ── Schedule ──
    public class ScheduleDto
    {
        public Guid Id { get; set; }
        public Guid WorkflowId { get; set; }
        public string WorkflowName { get; set; } = string.Empty;
        public string CronExpression { get; set; } = string.Empty;
        public string? Timezone { get; set; }
        public bool IsActive { get; set; }
        public DateTime? LastRunAt { get; set; }
        public DateTime? NextRunAt { get; set; }
    }

    public class CreateScheduleRequest
    {
        [Required]
        public Guid WorkflowId { get; set; }
        [Required, MaxLength(100)]
        public string CronExpression { get; set; } = string.Empty;
        [MaxLength(100)]
        public string? Timezone { get; set; }
    }

    // ── Audit ──
    public class AuditLogDto
    {
        public Guid Id { get; set; }
        public string? UserName { get; set; }
        public string Action { get; set; } = string.Empty;
        public string EntityType { get; set; } = string.Empty;
        public Guid? EntityId { get; set; }
        public string? Details { get; set; }
        public DateTime Timestamp { get; set; }
    }

    // ── Paged Result ──
    public class PagedResult<T>
    {
        public List<T> Items { get; set; } = new();
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    }
}
