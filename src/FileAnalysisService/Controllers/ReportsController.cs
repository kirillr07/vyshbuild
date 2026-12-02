using FileAnalysisService.Data;
using FileAnalysisService.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FileAnalysisService.Controllers;

[ApiController]
[Route("api")]
public class ReportsController(AnalysisDbContext dbContext) : ControllerBase
{
    [HttpGet("assignments/{assignmentId}/reports")]
    public async Task<ActionResult<AssignmentReportsResponse>> GetByAssignment(
        string assignmentId,
        CancellationToken cancellationToken)
    {
        var entities = await dbContext.BuildReports
            .AsNoTracking()
            .Where(x => x.AssignmentId == assignmentId)
            .OrderByDescending(x => x.CheckedAt)
            .ToListAsync(cancellationToken);

        var reports = entities.Select(BuildReportResponse.FromEntity).ToList();
        var successCount = reports.Count(r => r.IsSuccess);
        var failedCount = reports.Count - successCount;

        return Ok(new AssignmentReportsResponse(
            assignmentId,
            reports.Count,
            successCount,
            failedCount,
            reports));
    }

    [HttpGet("reports/{reportId:guid}")]
    public async Task<ActionResult<BuildReportResponse>> GetById(Guid reportId, CancellationToken cancellationToken)
    {
        var entity = await dbContext.BuildReports
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == reportId, cancellationToken);

        if (entity is null)
        {
            return NotFound(new { error = "ReportNotFound", message = $"Report '{reportId}' was not found." });
        }

        return Ok(BuildReportResponse.FromEntity(entity));
    }
}
