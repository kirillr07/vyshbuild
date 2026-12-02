using FileStoringService.Data;
using FileStoringService.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FileStoringService.Controllers;

[ApiController]
[Route("api/files")]
public class FilesController(StoringDbContext dbContext, LocalFileStorage fileStorage) : ControllerBase
{
    [HttpGet("{fileId:guid}")]
    public async Task<IActionResult> Download(Guid fileId, CancellationToken cancellationToken)
    {
        var submission = await dbContext.Submissions
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.FileId == fileId, cancellationToken);

        if (submission is null)
        {
            return NotFound(new { error = "FileNotFound", message = $"File '{fileId}' was not found." });
        }

        var stream = fileStorage.OpenRead(submission.StoredFileName);
        if (stream is null)
        {
            return NotFound(new { error = "ArtifactMissing", message = $"Artifact for file '{fileId}' is missing on disk." });
        }

        return File(stream, "application/octet-stream", submission.OriginalFileName);
    }
}
