using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using ATRIA.IntegrationTests.Setup;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Testcontainers.Redis;

// Bütün test sınıfları aynı ortamı paylaşır: veritabanı, Redis ve API bir kez açılır, testler bitince kapanır
[assembly: AssemblyFixture(typeof(AtriaFixture))]

namespace ATRIA.IntegrationTests.Setup;

// Testlerin ortamı: Docker'da geçici PostgreSQL ve Redis, üstünde Atria'nın kendisi. Docker Desktop açık olmalı.
// Kapların kapısını (port) Docker seçer; bilgisayardaki PostgreSQL ve Redis ile karışmaz, atria_db'ye hiç dokunulmaz.
public sealed class AtriaFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer postgres = new PostgreSqlBuilder("postgres:17.5").Build();
    private readonly RedisContainer redis = new RedisBuilder("redis:8").Build();

    private AtriaApi? api;
    private int lastCompanyNumber;

    public AtriaApi Api
    {
        get { return api ?? throw new InvalidOperationException("Test ortamı henüz hazır değil."); }
    }

    public async ValueTask InitializeAsync()
    {
        await Task.WhenAll(postgres.StartAsync(), redis.StartAsync());
        await CreateTablesAsync();

        api = new AtriaApi(TestSettings.Create(postgres.GetConnectionString(), redis.GetConnectionString()));
        api.StartServer();
    }

    public async ValueTask DisposeAsync()
    {
        if (api is not null)
        {
            await api.DisposeAsync();
        }

        await redis.DisposeAsync();
        await postgres.DisposeAsync();
    }

    // Her test kendi şirketini kurar: bir testin kilitlediği hesap başka bir testi etkilemez
    public async Task<TestCompany> CreateCompanyAsync(CompanyStatus status = CompanyStatus.Active)
    {
        int number = Interlocked.Increment(ref lastCompanyNumber);
        var company = new Company
        {
            Name = $"Test Şirketi {number}",
            Code = $"TST-{number:D4}",
            Plan = SubscriptionPlan.Standard,
            Status = status,
            SubscriptionEndDate = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(1),
            UserLimit = 50
        };

        await using AsyncServiceScope scope = Api.Services.CreateAsyncScope();
        AppDbContext context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        context.Companies.Add(company);
        await context.SaveChangesAsync();

        return new TestCompany(Api, company);
    }

    // Boş veritabanına bütün migration'lar uygulanır. API açılırken rolleri yazdığı için tablolar ondan ÖNCE hazır olmalı.
    private async Task CreateTablesAsync()
    {
        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(postgres.GetConnectionString())
            .Options;

        await using var context = new AppDbContext(options, new Nobody());
        await context.Database.MigrateAsync();
    }

    // Tablolar kurulurken giriş yapmış kimse yok
    private sealed class Nobody : ICurrentUserService
    {
        public Guid? UserId { get { return null; } }
        public Guid? CompanyId { get { return null; } }
        public bool IsAuthenticated { get { return false; } }

        public bool IsInRole(string role)
        {
            return false;
        }
    }
}