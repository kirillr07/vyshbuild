namespace Gateway.Models;

public record SubmissionDto(
    Guid SubmissionId,
    Guid FileId,
    string StudentName,
    string AssignmentId,
    string FileName,
    long FileSize,
    DateTime CreatedAt);
