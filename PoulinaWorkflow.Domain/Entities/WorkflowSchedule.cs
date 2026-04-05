namespace PoulinaWorkflow.Domain.Entities
{
    public class WorkflowSchedule
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid WorkflowId { get; set; }
        public string CronExpression { get; set; } = string.Empty;
        public string? Timezone { get; set; } = "UTC";
        public bool IsActive { get; set; } = true;
        public DateTime? LastRunAt { get; set; }
        public DateTime? NextRunAt { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Workflow? Workflow { get; set; }
    }
}
