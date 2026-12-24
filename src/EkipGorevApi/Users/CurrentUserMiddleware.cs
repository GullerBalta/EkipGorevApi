using EkipGorevApi.Data;
using EkipGorevApi.Errors;

namespace EkipGorevApi.Users;

public class CurrentUserMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-User-Id";

    public async Task InvokeAsync(HttpContext context, AppDbContext db, CurrentUser currentUser)
    {
        if (!int.TryParse(context.Request.Headers[HeaderName], out var userId))
            throw new ApiException(StatusCodes.Status401Unauthorized,
                $"{HeaderName} başlığında geçerli bir kullanıcı numarası gönderilmelidir.");

        currentUser.User = await db.Users.FindAsync(userId)
            ?? throw new ApiException(StatusCodes.Status401Unauthorized,
                $"{userId} numaralı kullanıcı bulunamadı.");

        await next(context);
    }
}