using Microsoft.AspNetCore.Diagnostics;

namespace KitapApi.Services;

/// <summary>
/// Converts request binding failures (for example malformed JSON) into 400 ProblemDetails
/// responses instead of generic 500 errors.
/// </summary>
public sealed class BadRequestExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not BadHttpRequestException badRequest) return false;

        context.Response.StatusCode = badRequest.StatusCode;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails = { Status = badRequest.StatusCode, Title = "Geçersiz istek", Detail = "İstek gövdesi okunamadı." }
        });
    }
}
