using Microsoft.AspNetCore.Mvc;
using PoulinaWorkflow.Application.DTOs;
using PoulinaWorkflow.Application.Interfaces;

namespace PoulinaWorkflow.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DashboardController : ControllerBase
    {
        private readonly IDashboardService _dashboardService;

        public DashboardController(IDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        [HttpGet("stats")]
        public async Task<ActionResult<DashboardStatsDto>> GetStats()
        {
            var stats = await _dashboardService.GetStatsAsync();
            return Ok(stats);
        }

        [HttpGet("audit-logs")]
        public async Task<ActionResult<PagedResult<AuditLogDto>>> GetAuditLogs(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 50)
        {
            var result = await _dashboardService.GetAuditLogsAsync(page, pageSize);
            return Ok(result);
        }
    }
}
