using Microsoft.AspNetCore.Mvc;
using ProjectManagement.Application;
namespace ProjectManagement.Api;

public sealed class ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try { await next(context); }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested) { }
        catch (Exception ex) when (!context.Response.HasStarted)
        {
            var (status, title, detail) = ex switch
            {
                NotFoundException => (404, "Not found", ex.Message),
                ConflictException => (409, "Conflict", ex.Message),
                InvalidCredentialsException => (401, "Unauthorized", ex.Message),
                _ => (500, "Internal server error", "An unexpected error occurred.")
            };
            if (status == 500) logger.LogError(ex, "Request failed. TraceId: {TraceId}", context.TraceIdentifier);
            context.Response.Clear();
            context.Response.StatusCode = status;
            if (status == 401) context.Response.Headers["WWW-Authenticate"] = "Bearer";
            var problem = new ProblemDetails { Status = status, Title = title, Detail = detail, Instance = context.Request.Path };
            problem.Extensions["traceId"] = context.TraceIdentifier;
            await context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json", cancellationToken: context.RequestAborted);
        }
    }
}
