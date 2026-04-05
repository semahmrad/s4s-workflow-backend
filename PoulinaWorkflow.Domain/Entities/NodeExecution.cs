using PoulinaWorkflow.Domain.Enums;

namespace PoulinaWorkflow.Domain.Entities
{
    public class NodeExecution
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid ExecutionId { get; set; }
        public string NodeId { get; set; } = string.Empty;
        public string NodeLabel { get; set; } = string.Empty;
        public string NodeType { get; set; } = string.Empty;
        public NodeExecutionStatus Status { get; set; } = NodeExecutionStatus.Pending;
        public string? InputData { get; set; }
        public string? OutputData { get; set; }
        public string? ErrorMessage { get; set; }
        public int RetryCount { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? FinishedAt { get; set; }
        public long? DurationMs { get; set; }
        public WorkflowExecution? Execution { get; set; }
    }
}
