namespace Gateway.Models;

public record AssignmentReportsDto(
    string AssignmentId,
    int TotalSubmissions,
    int SuccessCount,
    int FailedCount,
    IReadOnlyList<BuildReportDto> Reports);
