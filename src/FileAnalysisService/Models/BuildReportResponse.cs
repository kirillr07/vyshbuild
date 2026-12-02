using FileAnalysisService.Data.Entities;

namespace FileAnalysisService.Models;

public record BuildReportResponse(
    Guid ReportId,
    Guid SubmissionId,
    string AssignmentId,
    string StudentName,
    bool IsSuccess,
    string Status,
    string Details,
    DateTime CheckedAt)
{
    public static BuildReportResponse FromEntity(BuildReportEntity entity) =>
        new(
            entity.Id,
            entity.SubmissionId,
            entity.AssignmentId,
            entity.StudentName,
            entity.IsSuccess,
            entity.Status,
            entity.Details,
            entity.CheckedAt);
}
