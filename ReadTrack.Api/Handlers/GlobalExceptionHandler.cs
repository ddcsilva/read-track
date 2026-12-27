using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using ReadTrack.Service.Contracts;

namespace ReadTrack.Api.Handlers;

public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, title) = exception switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, exception.Message),
            AuthorHasBooksException => (StatusCodes.Status409Conflict, exception.Message),
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "O registro foi alterado ou excluído."),
            _ => (StatusCodes.Status500InternalServerError, "Erro interno no servidor.")
        };

        if (status == StatusCodes.Status500InternalServerError)
            logger.LogError("Falha {ExceptionType} na requisição {TraceId}", exception.GetType().Name, context.TraceIdentifier);

        await Results.Problem(title: title, statusCode: status).ExecuteAsync(context);
        return true;
    }
}
