using ATRIA.API.ExceptionHandlers;
using ATRIA.API.Middlewares;
using ATRIA.API.Registrations;
using ATRIA.Application.Extensions;
using ATRIA.Infrastructure.Extensions;
using ATRIA.Persistence.Extensions;
using ATRIA.Persistence.Seeds;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// ================= SERVİSLER (DI'a kayıt) =================

// Her katman kendi servislerini kendisi kaydeder; Program.cs sadece çağırır.
builder.Services.AddApplicationServices(builder.Configuration);
builder.Services.AddPersistenceServices(builder.Configuration);
builder.Services.AddInfrastructureServices(builder.Configuration);

// Hata yakalayıcımız + .NET'in hata altyapısı (UseExceptionHandler bunları ister).
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// API'nin tarifini (OpenAPI belgesi) üretir; Scalar bunu okuyarak ekranı oluşturur.
builder.Services.AddOpenApi();

var app = builder.Build();
// ================= BAŞLANGIÇ VERİLERİ =================
// Roller her ortamda, test verisi (ABC Yazılım + kullanıcılar) sadece geliştirmede.
await DatabaseSeeder.SeedAsync(app.Services, app.Configuration, app.Environment.IsDevelopment());
// ================= İSTEK HATTI (middleware sırası ÖNEMLİ: yukarıdan aşağı çalışır) =================

// 1) En başta: sonraki adımların herhangi birinde hata olursa GlobalExceptionHandler yakalar.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    // 2) API tarifi ve Scalar ekranı sadece geliştirmede açık.
    app.MapOpenApi();
    app.MapScalarApiReference();

    // 3) GEÇİCİ test kullanıcısı. Giriş adımında silinecek.
    app.UseMiddleware<DevTestUserMiddleware>();
}

// 4) http isteklerini https'e yönlendir.
app.UseHttpsRedirection();

// 5) Endpoint'ler.
app.MapAllEndpoints();

app.Run();