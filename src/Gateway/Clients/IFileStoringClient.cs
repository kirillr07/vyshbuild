using Gateway.Models;

namespace Gateway.Clients;

public interface IFileStoringClient
{
    Task<SubmissionDto> UploadSubmissionAsync(
        string studentName,
        string assignmentId,
        IFormFile file,
        CancellationToken cancellationToken);
}
