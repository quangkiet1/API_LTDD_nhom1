using BepCoSan.Services;
using Microsoft.AspNetCore.Diagnostics;

namespace BepCoSan.Middleware;

public sealed class InventoryExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not InventoryException error) return false;
        context.Response.StatusCode = error.Status;
        await context.Response.WriteAsJsonAsync(new { code = error.Code, message = error.Message }, cancellationToken);
        return true;
    }
}
