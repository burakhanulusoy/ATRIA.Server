using ATRIA.API.ExceptionHandlers;
using ATRIA.API.Registrations;
using ATRIA.Application.Extensions;
using ATRIA.Infrastructure.Extensions;
using ATRIA.Persistence.Extensions;
using ATRIA.Persistence.Seeds;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// ================= SERVİSLER (DI'a kayıt) =================

// Her katman kendi servislerini kendisi kaydeder. (JWT doğrulama Infrastructure'ın içinde.)
builder.Services.AddApplicationServices(builder.Configuration);
builder.Services.AddPersistenceServices(builder.Configuration);
builder.Services.AddInfrastructureServices(builder.Configuration);

// Yetki kuralları (policy'ler + "her şey varsayılan olarak korumalı" kuralı).
builder.Services.AddAuthorizationPolicies();

// Hata yakalayıcımız + .NET'in hata altyapısı.
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// API tarifi (OpenAPI). Scalar endpoint listesini buradan gösterir.
builder.Services.AddOpenApi();

var app = builder.Build();

// ================= BAŞLANGIÇ VERİLERİ =================
// Roller her ortamda, test verisi (ABC Yazılım + kullanıcılar) sadece geliştirmede.
await DatabaseSeeder.SeedAsync(app.Services, app.Configuration, app.Environment.IsDevelopment());

// ================= İSTEK HATTI (yukarıdan aşağı çalışır, SIRA ÖNEMLİ) =================

// 1) En başta: sonraki adımların hatalarını yakalar.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    // 2) API tarifi ve Scalar sadece geliştirmede. AllowAnonymous: varsayılan kural her şeyi kapattığı için
    //    bu sayfaları açabilmek adına bilerek açıyoruz.
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
}

// 3) http → https
app.UseHttpsRedirection();

// 4) KİMLİK DOĞRULAMA: "Sen kimsin?" Token'ı okur, doğrular, HttpContext.User'ı doldurur.
app.UseAuthentication();

// 5) YETKİ: "Buna iznin var mı?" Endpoint'in kuralına bakar; uymuyorsa 401/403 döner, endpoint hiç çalışmaz.
//    Sıra önemli: önce kim olduğunu bilmeliyiz, sonra yetkisine bakabiliriz.
app.UseAuthorization();

// 6) Endpoint'ler
app.MapAllEndpoints();

app.Run();