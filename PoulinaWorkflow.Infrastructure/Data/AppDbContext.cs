using Microsoft.EntityFrameworkCore;
using PoulinaWorkflow.Domain.Entities;
using PoulinaWorkflow.Domain.Enums;

namespace PoulinaWorkflow.Infrastructure.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<Workflow> Workflows { get; set; }
        public DbSet<WorkflowExecution> WorkflowExecutions { get; set; }
        public DbSet<NodeExecution> NodeExecutions { get; set; }
        public DbSet<Credential> Credentials { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<WorkflowSchedule> WorkflowSchedules { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>(entity =>
            {
                entity.ToTable("Users");
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.Email).IsUnique();
                entity.Property(e => e.FullName).HasMaxLength(100).IsRequired();
                entity.Property(e => e.Email).HasMaxLength(255).IsRequired();
                entity.Property(e => e.PasswordHash).IsRequired();
                entity.Property(e => e.Role).HasMaxLength(50).IsRequired();
            });

            modelBuilder.Entity<Workflow>(entity =>
            {
                entity.ToTable("Workflows");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).HasMaxLength(255).IsRequired();
                entity.Property(e => e.Description).HasColumnType("nvarchar(max)");
                entity.Property(e => e.Category).HasMaxLength(50);
                entity.Property(e => e.Tags).HasMaxLength(500);
                entity.Property(e => e.Nodes).HasColumnType("nvarchar(max)");
                entity.Property(e => e.Connections).HasColumnType("nvarchar(max)");
                entity.HasOne(e => e.CreatedBy)
                    .WithMany(u => u.Workflows)
                    .HasForeignKey(e => e.CreatedById)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<WorkflowExecution>(entity =>
            {
                entity.ToTable("WorkflowExecutions");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.TriggerType).HasMaxLength(50);
                entity.Property(e => e.TriggerData).HasColumnType("nvarchar(max)");
                entity.Property(e => e.OutputResults).HasColumnType("nvarchar(max)");
                entity.Property(e => e.ErrorLog).HasColumnType("nvarchar(max)");
                entity.HasOne(e => e.Workflow)
                    .WithMany(w => w.Executions)
                    .HasForeignKey(e => e.WorkflowId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(e => e.TriggeredBy)
                    .WithMany()
                    .HasForeignKey(e => e.TriggeredById)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<NodeExecution>(entity =>
            {
                entity.ToTable("NodeExecutions");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.NodeId).HasMaxLength(100).IsRequired();
                entity.Property(e => e.NodeLabel).HasMaxLength(255).IsRequired();
                entity.Property(e => e.NodeType).HasMaxLength(50).IsRequired();
                entity.Property(e => e.InputData).HasColumnType("nvarchar(max)");
                entity.Property(e => e.OutputData).HasColumnType("nvarchar(max)");
                entity.HasOne(e => e.Execution)
                    .WithMany(ex => ex.NodeExecutions)
                    .HasForeignKey(e => e.ExecutionId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Credential>(entity =>
            {
                entity.ToTable("Credentials");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Name).HasMaxLength(255).IsRequired();
                entity.Property(e => e.Type).HasMaxLength(50).IsRequired();
                entity.Property(e => e.EncryptedData).HasColumnType("nvarchar(max)").IsRequired();
                entity.HasOne(e => e.Owner)
                    .WithMany()
                    .HasForeignKey(e => e.OwnerId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<AuditLog>(entity =>
            {
                entity.ToTable("AuditLogs");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Action).HasMaxLength(100).IsRequired();
                entity.Property(e => e.EntityType).HasMaxLength(100).IsRequired();
                entity.Property(e => e.Details).HasColumnType("nvarchar(max)");
                entity.Property(e => e.IpAddress).HasMaxLength(50);
                entity.HasOne(e => e.User)
                    .WithMany(u => u.AuditLogs)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<WorkflowSchedule>(entity =>
            {
                entity.ToTable("WorkflowSchedules");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.CronExpression).HasMaxLength(100).IsRequired();
                entity.Property(e => e.Timezone).HasMaxLength(100);
                entity.HasOne(e => e.Workflow)
                    .WithMany(w => w.Schedules)
                    .HasForeignKey(e => e.WorkflowId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Seed default admin user
            modelBuilder.Entity<User>().HasData(new User
            {
                Id = Guid.Parse("00000000-0000-0000-0000-000000000001"),
                FullName = "Admin",
                Email = "admin@poulina.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!"),
                Role = UserRoles.Admin,
                IsActive = true,
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            });
        }
    }
}
