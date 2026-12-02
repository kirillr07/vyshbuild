using FileStoringService.Data;
using FileStoringService.Data.Entities;
using FileStoringService.Models;
using FileStoringService.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FileStoringService.Controllers;

[ApiController]
[Route("api/submissions")]
public class SubmissionsController(StoringDbContext dbContext, LocalFileStorage fileStorage) : ControllerBase
{
    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<SubmissionResponse>> Create(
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

        var submissionId = Guid.NewGuid();
        var fileId = Guid.NewGuid();
        var originalFileName = Path.GetFileName(file.FileName);
        if (string.IsNullOrWhiteSpace(originalFileName))
        {
            originalFileName = "submission.bin";
        }

        var storedFileName = await fileStorage.SaveAsync(fileId, file, cancellationToken);

        var entity = new SubmissionEntity
        {
            Id = submissionId,
            FileId = fileId,
            StudentName = studentName.Trim(),
            AssignmentId = assignmentId.Trim(),
            OriginalFileName = originalFileName,
            StoredFileName = storedFileName,
            FileSize = file.Length,
            CreatedAt = DateTime.UtcNow
        };

        try
        {
            dbContext.Submissions.Add(entity);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            fileStorage.DeleteIfExists(storedFileName);
            throw;
        }

        var response = ToResponse(entity);
        return CreatedAtAction(nameof(GetById), new { submissionId = entity.Id }, response);
    }

    [HttpGet("{submissionId:guid}")]
    public async Task<ActionResult<SubmissionResponse>> GetById(Guid submissionId, CancellationToken cancellationToken)
    {
        var entity = await dbContext.Submissions
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == submissionId, cancellationToken);

        if (entity is null)
        {
            return NotFound(new { error = "SubmissionNotFound", message = $"Submission '{submissionId}' was not found." });
        }

        return Ok(ToResponse(entity));
    }

    private static SubmissionResponse ToResponse(SubmissionEntity entity) =>
        new(
            entity.Id,
            entity.FileId,
            entity.StudentName,
            entity.AssignmentId,
            entity.OriginalFileName,
            entity.FileSize,
            entity.CreatedAt);
}
