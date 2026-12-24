using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EkipGorevApi.Tests;

// API'yi bellekte ayağa kaldırır. Her test kendi geçici SQLite dosyasını kullanır,
// böylece testler birbirini ve geliştirme veritabanını etkilemez.
public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databasePath =
        Path.Combine(Path.GetTempPath(), $"ekipgorev-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Pooling kapalı: bağlantı havuzu dosyayı açık tutarsa test sonunda silinemez.
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={_databasePath};Pooling=False");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        File.Delete(_databasePath);
    }
}