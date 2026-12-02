using Gateway.Clients;
using Gateway.Models;
using Microsoft.AspNetCore.Mvc;

namespace Gateway.Controllers;

[ApiController]
[Route("api/assignments")]
public class ReportsController(IFileAnalysisClient fileAnalysisClient) : ControllerBase
{
    [HttpGet("{assignmentId}/reports")]
    public async Task<ActionResult<AssignmentReportsDto>> GetByAssignment(
        string assignmentId,
        CancellationToken cancellationToken)
    {
        var reports = await fileAnalysisClient.GetAssignmentReportsAsync(assignmentId, cancellationToken);
        return Ok(reports);
    }
}
