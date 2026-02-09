using FluentValidation;
using Marcel.Application.Common;

namespace Marcel.Api.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task Invoke(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ValidationException ex)
        {
            await WriteErrorAsync(
                context,
                400,
                "Validation failed.",
                ex.Errors.Select(x => x.ErrorMessage).Distinct().ToArray());
        }
        catch (AppException ex)
        {
            await WriteErrorAsync(context, ex.StatusCode, ex.Message, ex.Errors.ToArray());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled server error");
            await WriteErrorAsync(context, 500, "An unexpected error occurred.", ["InternalServerError"]);
        }
    }

    private static async Task WriteErrorAsync(HttpContext context, int statusCode, string message, IReadOnlyCollection<string> errors)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        var response = ApiResponse<object>.Fail(message, errors.ToArray());
        await context.Response.WriteAsJsonAsync(response);
    }
}
