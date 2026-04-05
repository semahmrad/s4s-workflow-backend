using PoulinaWorkflow.Domain.Enums;

namespace PoulinaWorkflow.Domain.Entities
{
    public class WorkflowExecution
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid WorkflowId { get; set; }
        public string TriggerType { get; set; } = "Manual";
        public ExecutionStatus Status { get; set; } = ExecutionStatus.Pending;
        public DateTime? StartedAt { get; set; }
        public DateTime? FinishedAt { get; set; }
        public long? DurationMs { get; set; }
        public string? TriggerData { get; set; }
        public string? OutputResults { get; set; }
        public string? ErrorLog { get; set; }
        public int NodesExecuted { get; set; }
        public int NodesFailed { get; set; }
        public Guid? TriggeredById { get; set; }
        public User? TriggeredBy { get; set; }
        public Workflow? Workflow { get; set; }
        public ICollection<NodeExecution>? NodeExecutions { get; set; }
    }
}
