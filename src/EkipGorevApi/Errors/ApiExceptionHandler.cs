using Microsoft.AspNetCore.Diagnostics;

namespace EkipGorevApi.Errors;

public class ApiExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        // Beklenmeyen hatalar burada ele alınmaz, ayrıntı sızdırmadan 500 döner.
        if (exception is not ApiException apiException)
            return false;

        await TypedResults
            .Problem(detail: apiException.Message, statusCode: apiException.StatusCode)
            .ExecuteAsync(context);

        return true;
    }
}