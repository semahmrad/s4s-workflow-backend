namespace PoulinaWorkflow.Domain.Entities
{
    public class Workflow
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Category { get; set; }
        public string? Tags { get; set; }
        public bool IsActive { get; set; } = true;
        public int Version { get; set; } = 1;
        public string? Nodes { get; set; }
        public string? Connections { get; set; }
        public Guid? CreatedById { get; set; }
        public User? CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<WorkflowExecution>? Executions { get; set; }
        public ICollection<WorkflowSchedule>? Schedules { get; set; }
    }
}
