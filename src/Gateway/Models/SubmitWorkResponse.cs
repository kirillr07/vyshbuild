namespace Gateway.Models;

public record SubmitWorkResponse(
    SubmissionDto Submission,
    BuildReportDto Report);
