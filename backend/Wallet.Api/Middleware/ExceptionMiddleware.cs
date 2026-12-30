using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Wallet.Api.Services;

namespace Wallet.Api.Middleware;

public class ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try { await next(context); }
        catch (AppException ex)
        {
            context.Response.StatusCode = ex.StatusCode;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = ex.StatusCode, Title = ex.Message,
                Detail = ex.Message, Type = $"https://wallet.local/errors/{ex.Code}",
                Extensions = { ["code"] = ex.Code }
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled request failure");
            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = 500, Title = "Internal server error",
                Detail = "An unexpected error occurred.",
                Extensions = { ["code"] = "INTERNAL_ERROR" }
            });
        }
    }
}
