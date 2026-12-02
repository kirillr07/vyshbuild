namespace FileAnalysisService.Data.Entities;

public class BuildReportEntity
{
    public Guid Id { get; set; }
    public Guid SubmissionId { get; set; }
    public Guid FileId { get; set; }
    public string AssignmentId { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public bool IsSuccess { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public DateTime CheckedAt { get; set; }
}
