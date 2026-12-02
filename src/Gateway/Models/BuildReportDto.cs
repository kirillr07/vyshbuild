namespace Gateway.Models;

public record BuildReportDto(
    Guid ReportId,
    Guid SubmissionId,
    string AssignmentId,
    string StudentName,
    bool IsSuccess,
    string Status,
    string Details,
    DateTime CheckedAt);
