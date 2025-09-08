using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;

namespace Tienda.Api.Errors;

public sealed class ErrorHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ErrorHandlingMiddleware> _log;

    public ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> log)
    {
        _next = next; _log = log;
    }

    public async Task Invoke(HttpContext ctx)
    {
        try
        {
            await _next(ctx);
        }
        catch (AppException ex)
        {
            _log.LogWarning(ex, "AppException {Code}", ex.Code);
            await WriteProblem(ctx, ex.StatusCode, ex.Message, ex.Code);
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Unhandled");
            await WriteProblem(ctx, (int)HttpStatusCode.InternalServerError, "Unexpected error", "unexpected_error");
        }
    }

    private static async Task WriteProblem(HttpContext ctx, int status, string detail, string? code)
    {
        ctx.Response.ContentType = "application/problem+json";
        ctx.Response.StatusCode = status;
        var problem = new
        {
            type = code is null ? "about:blank" : $"urn:tienda:error:{code}",
            title = ReasonPhrases.GetReasonPhrase(status),
            status,
            detail
        };
        await ctx.Response.WriteAsync(JsonSerializer.Serialize(problem));
    }
}