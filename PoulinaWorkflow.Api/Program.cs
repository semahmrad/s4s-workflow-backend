using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using PoulinaWorkflow.Api.Hubs;
using PoulinaWorkflow.Api.Middleware;
using PoulinaWorkflow.Domain.Interfaces;
using PoulinaWorkflow.Infrastructure;
using PoulinaWorkflow.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

// ── Connection String ──
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Server=localhost,1433;Database=PoulinaWorkflow;User Id=sa;Password=YourPassword123!;Encrypt=False;TrustServerCertificate=True;";

// ── Clean Architecture DI (Domain → Application → Infrastructure) ──
builder.Services.AddInfrastructure(connectionString);

// ── SignalR Hub Notifier (API layer — bridges SignalR to Domain interface) ──
builder.Services.AddScoped<IWorkflowHubNotifier, SignalRWorkflowHubNotifier>();

// ── ASP.NET Core Services ──
builder.Services.AddHttpClient();
builder.Services.AddDataProtection();
builder.Services.AddSignalR();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Poulina Workflow API", Version = "v1" });
});

// ── CORS ──
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngular", policy =>
        policy.WithOrigins("http://localhost:4200", "http://10.0.2.2:5200")
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials());
});

var app = builder.Build();

// ── Auto-migrate database ──
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<ErrorHandlingMiddleware>();
app.UseCors("AllowAngular");

app.MapControllers();
app.MapHub<WorkflowHub>("/hubs/workflow");

app.Run();
