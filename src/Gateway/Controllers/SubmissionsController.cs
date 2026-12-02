using Gateway.Clients;
using Gateway.Models;
using Microsoft.AspNetCore.Mvc;

namespace Gateway.Controllers;

[ApiController]
[Route("api/submissions")]
public class SubmissionsController(
    IFileStoringClient fileStoringClient,
    IFileAnalysisClient fileAnalysisClient) : ControllerBase
{
    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<SubmitWorkResponse>> Submit(
        [FromForm] string studentName,
        [FromForm] string assignmentId,
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(studentName) || string.IsNullOrWhiteSpace(assignmentId))
        {
            return BadRequest(new { error = "ValidationError", message = "studentName and assignmentId are required." });
        }

        if (file is null)
        {
            return BadRequest(new { error = "ValidationError", message = "file is required." });
        }

        var submission = await fileStoringClient.UploadSubmissionAsync(
            studentName.Trim(),
            assignmentId.Trim(),
            file,
            cancellationToken);

        BuildReportDto report;
        try
        {
            report = await fileAnalysisClient.AnalyzeAsync(submission, cancellationToken);
        }
        catch (DownstreamServiceException ex)
        {
            throw new DownstreamServiceException(
                ex.ServiceName,
                ex.StatusCode,
                "AnalysisUnavailable",
                $"Submission was saved (id: {submission.SubmissionId}), but analysis failed: {ex.Message}",
                submission.SubmissionId);
        }

        return StatusCode(StatusCodes.Status201Created, new SubmitWorkResponse(submission, report));
    }
}
