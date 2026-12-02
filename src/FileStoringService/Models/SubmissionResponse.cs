namespace FileStoringService.Models;

public record SubmissionResponse(
    Guid SubmissionId,
    Guid FileId,
    string StudentName,
    string AssignmentId,
    string FileName,
    long FileSize,
    DateTime CreatedAt);
