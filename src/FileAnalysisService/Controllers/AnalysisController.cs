using FileAnalysisService.Clients;
using FileAnalysisService.Data;
using FileAnalysisService.Data.Entities;
using FileAnalysisService.Models;
using FileAnalysisService.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FileAnalysisService.Controllers;

[ApiController]
[Route("api/analysis")]
public class AnalysisController(
    AnalysisDbContext dbContext,
    FileStoringClient fileStoringClient,
    BuildAnalyzer buildAnalyzer) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<BuildReportResponse>> Analyze(
        [FromBody] AnalyzeSubmissionRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.StudentName) || string.IsNullOrWhiteSpace(request.AssignmentId))
        {
            return BadRequest(new { error = "ValidationError", message = "StudentName and AssignmentId are required." });
        }

        var existing = await dbContext.BuildReports
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.SubmissionId == request.SubmissionId, cancellationToken);

        if (existing is not null)
        {
            return Ok(BuildReportResponse.FromEntity(existing));
        }

        DownloadedFile? downloaded;
        try
        {
            downloaded = await fileStoringClient.DownloadFileAsync(request.FileId, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException ||
                                   (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                error = "FileStoringUnavailable",
                message = "Could not download file from FileStoringService."
            });
        }

        if (downloaded is null)
        {
            return NotFound(new { error = "FileNotFound", message = $"File '{request.FileId}' was not found in FileStoringService." });
        }

        var analysis = buildAnalyzer.Analyze(downloaded.Content, downloaded.FileName);

        var entity = new BuildReportEntity
        {
            Id = Guid.NewGuid(),
            SubmissionId = request.SubmissionId,
            FileId = request.FileId,
            AssignmentId = request.AssignmentId.Trim(),
            StudentName = request.StudentName.Trim(),
            IsSuccess = analysis.IsSuccess,
            Status = analysis.Status,
            Details = analysis.Details,
            CheckedAt = DateTime.UtcNow
        };

        dbContext.BuildReports.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = BuildReportResponse.FromEntity(entity);
        return CreatedAtAction(nameof(ReportsController.GetById), "Reports", new { reportId = entity.Id }, response);
    }
}
