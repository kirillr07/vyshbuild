namespace Gateway.Models;

public class DownstreamServiceException(
    string serviceName,
    int statusCode,
    string errorCode,
    string message,
    Guid? submissionId = null) : Exception(message)
{
    public string ServiceName { get; } = serviceName;
    public int StatusCode { get; } = statusCode;
    public string ErrorCode { get; } = errorCode;
    public Guid? SubmissionId { get; } = submissionId;
}
