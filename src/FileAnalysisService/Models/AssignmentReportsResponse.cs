namespace FileAnalysisService.Models;

public record AssignmentReportsResponse(
    string AssignmentId,
    int TotalSubmissions,
    int SuccessCount,
    int FailedCount,
    IReadOnlyList<BuildReportResponse> Reports);
