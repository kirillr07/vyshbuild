using Gateway.Models;

namespace Gateway.Middleware;

public class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (DownstreamServiceException ex)
        {
            logger.LogWarning(ex, "Downstream service failure in {ServiceName}: {Message}", ex.ServiceName, ex.Message);

            context.Response.StatusCode = ex.StatusCode;
            await context.Response.WriteAsJsonAsync(new
            {
                error = ex.ErrorCode,
                service = ex.ServiceName,
                message = ex.Message,
                submissionId = ex.SubmissionId
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception in Gateway.");

            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(new
            {
                error = "InternalServerError",
                message = "An unexpected error occurred in Gateway."
            });
        }
    }
}
