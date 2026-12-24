using System.Text.Json.Serialization;
using EkipGorevApi.Data;
using EkipGorevApi.Errors;
using EkipGorevApi.Services;
using EkipGorevApi.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter(allowIntegerValues: false)));

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddScoped<CurrentUser>();

builder.Services.AddScoped<TaskService>();
builder.Services.AddScoped<WorkloadReportService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    // Swagger'daki "Authorize" düğmesi, girilen numarayı her isteğe başlık olarak ekler.
    options.AddSecurityDefinition("UserId", new OpenApiSecurityScheme
    {
        Name = CurrentUserMiddleware.HeaderName,
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Description = "Kullanıcı numarası: 1 Ayşe (yönetici), 2 Mehmet, 3 Zeynep, 4 Can"
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new OpenApiSecurityScheme
        {
            Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "UserId" }
        }] = []
    });
});

var app = builder.Build();

// Veritabanı ve hazır kullanıcılar ilk açılışta kendiliğinden oluşur.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();

    // "dotnet run --project src/EkipGorevApi -- seed": örnek veriyi ekler ve çıkar.
    if (args.Contains("seed"))
    {
        await SampleDataSeeder.SeedAsync(db, DateTime.UtcNow);
        return;
    }
}

app.UseExceptionHandler();
app.UseStatusCodePages();

app.UseSwagger();
app.UseSwaggerUI();

// Swagger sayfası başlıksız açılabilsin diye kontrol yalnızca /api adreslerinde yapılır.
app.UseWhen(
    context => context.Request.Path.StartsWithSegments("/api"),
    api => api.UseMiddleware<CurrentUserMiddleware>());

app.MapControllers();

app.Run();