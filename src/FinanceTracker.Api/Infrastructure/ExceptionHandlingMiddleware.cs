using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Api.Infrastructure;

public class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (AppException ex)
        {
            await WriteAsync(context, ex.StatusCode, ex.Message);
        }
        catch (DbUpdateException ex)
        {
            logger.LogWarning(ex, "Ошибка обновления БД");
            await WriteAsync(context, StatusCodes.Status409Conflict,
                "Операция не может быть выполнена: нарушены ограничения целостности данных.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Необработанное исключение");
            await WriteAsync(context, StatusCodes.Status500InternalServerError,
                "Внутренняя ошибка сервера.");
        }
    }

    private static async Task WriteAsync(HttpContext context, int status, string message)
    {
        if (context.Response.HasStarted) return;

        context.Response.Clear();
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = status,
            Title = message
        });
    }
}
