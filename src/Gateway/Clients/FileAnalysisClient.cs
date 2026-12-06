using System.Net.Http.Json;
using Gateway.Models;

namespace Gateway.Clients;

public class FileAnalysisClient(HttpClient httpClient) : IFileAnalysisClient
{
    private const string ServiceName = "FileAnalysisService";

    public Task<BuildReportDto> AnalyzeAsync(SubmissionDto submission, CancellationToken cancellationToken)
    {
        var payload = new
        {
            submissionId = submission.SubmissionId,
            fileId = submission.FileId,
            studentName = submission.StudentName,
            assignmentId = submission.AssignmentId
        };

        return DownstreamHttpHelper.SendAndReadJsonAsync<BuildReportDto>(
            httpClient,
            () => new HttpRequestMessage(HttpMethod.Post, "api/analysis")
            {
                Content = JsonContent.Create(payload)
            },
            ServiceName,
            cancellationToken);
    }

    public Task<AssignmentReportsDto> GetAssignmentReportsAsync(string assignmentId, CancellationToken cancellationToken)
    {
        var encodedAssignmentId = Uri.EscapeDataString(assignmentId);
        return DownstreamHttpHelper.SendAndReadJsonAsync<AssignmentReportsDto>(
            httpClient,
            () => new HttpRequestMessage(HttpMethod.Get, $"api/assignments/{encodedAssignmentId}/reports"),
            ServiceName,
            cancellationToken);
    }

    public Task<BuildReportDto> GetReportByIdAsync(Guid reportId, CancellationToken cancellationToken) =>
        DownstreamHttpHelper.SendAndReadJsonAsync<BuildReportDto>(
            httpClient,
            () => new HttpRequestMessage(HttpMethod.Get, $"api/reports/{reportId}"),
            ServiceName,
            cancellationToken);
}
