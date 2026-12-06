using Gateway.Models;

namespace Gateway.Clients;

public interface IFileAnalysisClient
{
    Task<BuildReportDto> AnalyzeAsync(SubmissionDto submission, CancellationToken cancellationToken);
    Task<AssignmentReportsDto> GetAssignmentReportsAsync(string assignmentId, CancellationToken cancellationToken);
    Task<BuildReportDto> GetReportByIdAsync(Guid reportId, CancellationToken cancellationToken);
}
