using EkipGorevApi.Models;

namespace EkipGorevApi.Users;

// İsteği yapan kullanıcı. Her istek için CurrentUserMiddleware tarafından doldurulur.
public class CurrentUser
{
    public User User { get; set; } = null!;
}