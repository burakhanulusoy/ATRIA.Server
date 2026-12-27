using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Messaging.Helpers;
using ATRIA.Domain.Constants;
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

// Testlerin ortamı: Docker'da geçici PostgreSQL ve Redis, üstünde Atria'nın iki kopyası (canlıdaki gibi). Docker Desktop açık olmalı.
// Kapların kapısını (port) Docker seçer; bilgisayardaki PostgreSQL ve Redis ile karışmaz, atria_db'ye hiç dokunulmaz.
public sealed class AtriaFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer postgres = new PostgreSqlBuilder("postgres:17.5").Build();
    private readonly RedisContainer redis = new RedisBuilder("redis:8").Build();

    private AtriaApi? api;
    private AtriaApi? secondApi;
    private int lastCompanyNumber;
    private int lastOwnerNumber;

    public AtriaApi Api
    {
        get { return api ?? throw new InvalidOperationException("Test ortamı henüz hazır değil."); }
    }

    // Aynı veritabanına ve Redis'e bağlı ikinci kopya (TwoApisTests)
    public AtriaApi SecondApi
    {
        get { return secondApi ?? throw new InvalidOperationException("Test ortamı henüz hazır değil."); }
    }

    public async ValueTask InitializeAsync()
    {
        await Task.WhenAll(postgres.StartAsync(), redis.StartAsync());
        await CreateTablesAsync();

        // İki API aynı ayarlarla açılır: birinin verdiği token'ı diğeri de tanımalı
        IReadOnlyDictionary<string, string> settings =
            TestSettings.Create(postgres.GetConnectionString(), redis.GetConnectionString());

        api = new AtriaApi(settings);
        api.StartServer();

        secondApi = new AtriaApi(settings);
        secondApi.StartServer();

        await AddAiKeyAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (secondApi is not null)
        {
            await secondApi.DisposeAsync();
        }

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

        // Her şirketin duyuru kanalı vardır (panelden şirket kurulurken de açılır)
        var channel = new Conversation
        {
            CompanyId = company.Id,
            Type = ConversationType.CompanyChannel,
            Name = ChannelNames.General,
            Description = ChannelNames.GeneralDescription
        };

        await using AsyncServiceScope scope = Api.Services.CreateAsyncScope();
        AppDbContext context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        context.Companies.Add(company);
        context.Conversations.Add(channel);
        await context.SaveChangesAsync();

        return new TestCompany(Api, company, channel.Id);
    }

    // Uygulama sahibi: hiçbir şirkete bağlı değildir
    public Task<TestPerson> AddOwnerAsync()
    {
        int number = Interlocked.Increment(ref lastOwnerNumber);
        return TestPeople.CreateAsync(Api, company: null, RoleNames.AppOwner, $"sahip{number}");
    }

    // Kişinin giriş yapmış tarayıcısı
    public async Task<Visitor> LogInAsync(TestPerson person)
    {
        var visitor = new Visitor(Api);
        await visitor.LogInAsync(person);
        return visitor;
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
    // Yapay zekâ anahtarı olmadan hiçbir istek gönderilmez. Bu anahtar uydurma: istekler SpyAiProvider'a gider, OpenAI'a değil.
    private async Task AddAiKeyAsync()
    {
        await using AsyncServiceScope scope = Api.Services.CreateAsyncScope();
        IMessageEncryptor encryptor = scope.ServiceProvider.GetRequiredService<IMessageEncryptor>();
        AppDbContext context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var key = new AiApiKey { Name = "Test anahtarı", LastFour = "test", AddedByName = "Test" };
        key.EncryptedValue = encryptor.Encrypt("test-not-used", key.Id);

        context.AiApiKeys.Add(key);
        await context.SaveChangesAsync();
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