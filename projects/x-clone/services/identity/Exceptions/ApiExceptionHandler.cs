using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Identity.Service.Exceptions;

public class ApiExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        (int StatusCode, string Title) mapping = exception switch
        {
            ArgumentException => (StatusCodes.Status400BadRequest, exception.Message),
            InvalidCredentialsException => (StatusCodes.Status401Unauthorized, "Invalid username or password."),
            UsernameTakenException => (StatusCodes.Status409Conflict, exception.Message),
            EmailTakenException => (StatusCodes.Status409Conflict, exception.Message),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred.")
        };

        httpContext.Response.StatusCode = mapping.StatusCode;

        ProblemDetails problem = new()
        {
            Status = mapping.StatusCode,
            Title = mapping.Title
        };
        problem.Extensions["error"] = mapping.Title;

        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);

        return true;
    }
}
