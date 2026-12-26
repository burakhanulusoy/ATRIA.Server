using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Messaging.Helpers;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using ATRIA.Persistence.Context;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace ATRIA.Persistence.Seeds;

// SADECE GELİŞTİRME: yük testi verisi. Uç: POST /api/dev/load-test (uygulama sahibi, "yuk-testi" profili).
// Kararlar: proje notları, "Redis adımı, 2. adım kararları (26 Aralık 2026)".
//
//   DEV-0001             : 500 kişi, 10 departman, yaklaşık 1 milyon mesaj (en zor durum)
//   YUK-0002 .. YUK-0100 : 45-46 kişi, 4 departman, yaklaşık 20 bin mesaj
//   Kullanıcı adları     : mudur, ik, yonetici1.., calisan1.. (her şirkette aynı)
//
// Şirketler, kişiler ve sohbetler EF Core ile, milyonlarca mesaj COPY ile yazılır (LoadTestMessageWriter).
// Rastgelelik sabit tohumlu: her üretimde aynı dağılım çıkar, ölçümler karşılaştırılabilir.
public class LoadTestDataService(
    AppDbContext context,
    UserManager<AppUser> userManager,
    LoadTestMessageWriter messageWriter,
    LoadTestActivityWriter activityWriter,
    ILogger<LoadTestDataService> logger) : ILoadTestDataService
{
    private const int CompanyCount = 100;
    private const int MessageCount = 3_000_000;
    private const int HistoryDays = 730;
    private const int RandomSeed = 4821;
    private const string BigCompanyCode = "DEV-0001";

    private static readonly string[] DepartmentNames =
        ["Yazılım", "Satış", "Pazarlama", "Muhasebe", "Operasyon", "Destek", "Lojistik", "Hukuk", "Ar-Ge", "Kalite"];

    private static readonly string[] FirstNames =
        ["Ahmet", "Elif", "Mehmet", "Zeynep", "Mustafa", "Merve", "Emre", "Selin", "Burak", "Ayşe", "Can", "Derya", "Hakan", "İrem", "Kerem", "Esra", "Onur", "Gizem", "Serkan", "Pınar"];

    private static readonly string[] LastNames =
        ["Yılmaz", "Kaya", "Demir", "Çelik", "Şahin", "Yıldız", "Aydın", "Öztürk", "Arslan", "Doğan", "Kılıç", "Aslan", "Çetin", "Kara", "Koç", "Kurt", "Özdemir", "Şimşek", "Polat", "Korkmaz"];

    private readonly Random random = new(RandomSeed);

    public bool IsLoadTestDatabase()
    {
        return context.Database.GetDbConnection().Database == LoadTestMode.DatabaseName;
    }

    public async Task<bool> IsFilledAsync(CancellationToken cancellationToken = default)
    {
        return await context.Companies.AnyAsync(c => c.Code == BigCompanyCode, cancellationToken);
    }

    public async Task<LoadTestDataResult> GenerateAsync(string password, CancellationToken cancellationToken = default)
    {
        // Uç da kontrol ediyor; bu ikinci kilit, kod başka bir yerden çağrılırsa diye
        if (!IsLoadTestDatabase())
        {
            throw new InvalidOperationException($"Yük testi verisi sadece '{LoadTestMode.DatabaseName}' veritabanına yazılır.");
        }

        var stopwatch = Stopwatch.StartNew();
        context.Database.SetCommandTimeout(TimeSpan.FromMinutes(30));

        Dictionary<string, Guid> roleIds = await context.Roles.ToDictionaryAsync(r => r.Name!, r => r.Id, cancellationToken);
        // Şifre bir kez özetlenir: 5.000 kişi için ayrı ayrı özetlemek dakikalar alırdı
        string passwordHash = userManager.PasswordHasher.HashPassword(new AppUser(), password);

        var conversations = new List<LoadTestConversation>();
        int peopleCount = 0;

        await using (IDbContextTransaction transaction = await context.Database.BeginTransactionAsync(cancellationToken))
        {
            for (int number = 1; number <= CompanyCount; number++)
            {
                CompanyPlan plan = CreatePlan(number);
                conversations.AddRange(await AddCompanyAsync(plan, roleIds, passwordHash, cancellationToken));
                peopleCount += plan.People;
            }

            logger.LogInformation("Yük testi: {Companies} şirket, {People} kişi ve {Conversations} sohbet yazıldı",
                CompanyCount, peopleCount, conversations.Count);

            DateTime now = DateTime.UtcNow;
            await messageWriter.WriteAsync(conversations, MessageCount, now.AddDays(-HistoryDays), now, random, cancellationToken);
            await messageWriter.SetReadPositionsAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        }

        // PostgreSQL yeni verinin büyüklüğünü öğrensin; yoksa ilk ölçümler yanlış plan yüzünden yavaş çıkar.
        // VACUUM bir işlemin (transaction) içinde çalışamaz, bu yüzden en sonda.
        await context.Database.ExecuteSqlRawAsync("VACUUM ANALYZE", cancellationToken);

        return new LoadTestDataResult(CompanyCount, peopleCount, conversations.Count, MessageCount, (int)stopwatch.Elapsed.TotalSeconds);
    }


    // ---------- İŞ VERİSİ (2. parça) ----------

    public async Task<bool> HasActivityAsync(CancellationToken cancellationToken = default)
    {
        return await context.Meetings.IgnoreQueryFilters([QueryFilterNames.Company]).AnyAsync(cancellationToken);
    }

    public async Task<LoadTestActivityResult> AddActivityAsync(CancellationToken cancellationToken = default)
    {
        if (!IsLoadTestDatabase())
        {
            throw new InvalidOperationException($"Yük testi verisi sadece '{LoadTestMode.DatabaseName}' veritabanına yazılır.");
        }

        var stopwatch = Stopwatch.StartNew();
        context.Database.SetCommandTimeout(TimeSpan.FromMinutes(30));

        List<LoadTestTableResult> tables;
        await using (IDbContextTransaction transaction = await context.Database.BeginTransactionAsync(cancellationToken))
        {
            tables = await activityWriter.WriteAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        await context.Database.ExecuteSqlRawAsync("VACUUM ANALYZE", cancellationToken);
        return new LoadTestActivityResult(tables, (int)stopwatch.Elapsed.TotalSeconds);
    }




    // ---------- ŞİRKET ----------

    private static CompanyPlan CreatePlan(int number)
    {
        if (number == 1)
        {
            return new CompanyPlan(BigCompanyCode, "Dev Holding", People: 500, Departments: 10, DirectsPerPerson: 30, MessageShare: 1_000_000);
        }

        // 45 şirkette 46, 54 şirkette 45 kişi: dev şirketle birlikte tam 5.000
        int people = number <= 46 ? 46 : 45;
        return new CompanyPlan($"YUK-{number:D4}", $"Yük Testi {number}", people, Departments: 4, DirectsPerPerson: 8, MessageShare: 2_000_000 / 99.0);
    }

    // Şirketi, kişilerini ve sohbetlerini yazar; mesaj yazılacak sohbetleri döner
    private async Task<List<LoadTestConversation>> AddCompanyAsync(
        CompanyPlan plan,
        Dictionary<string, Guid> roleIds,
        string passwordHash,
        CancellationToken cancellationToken)
    {
        // Sıra önemli: departman yöneticisini, yönetici de departmanını gösterir. Önce yöneticisiz departmanlar yazılır.
        Company company = BuildCompany(plan);
        List<Department> departments = BuildDepartments(plan, company.Id);
        context.Companies.Add(company);
        context.Departments.AddRange(departments);
        await context.SaveChangesAsync(cancellationToken);

        List<LoadTestPerson> people = AddPeople(plan, company, departments, roleIds, passwordHash);
        await context.SaveChangesAsync(cancellationToken);

        foreach (Department department in departments)
        {
            department.ManagerId = people.First(p => p.Role == RoleNames.DepartmentManager && p.DepartmentId == department.Id).Id;
        }

        List<LoadTestConversation> conversations = AddChannels(plan, company.Id, departments, people);
        conversations.AddRange(AddDirects(plan, company.Id, people));
        await context.SaveChangesAsync(cancellationToken);

        context.ChangeTracker.Clear();   // Yazılan şirket bellekten çıksın, sonraki şirketler yavaşlamasın
        return conversations;
    }

    private static Company BuildCompany(CompanyPlan plan)
    {
        return new Company
        {
            Name = plan.Name,
            Code = plan.Code,
            Sector = "Yük testi",
            TaxOffice = "Test",
            TaxNumber = "0000000000",
            Phone = "0216 000 00 00",
            Email = $"info@{plan.Code.ToLowerInvariant()}.local",
            Address = "Yük testi adresi",
            Plan = SubscriptionPlan.Enterprise,
            Status = CompanyStatus.Active,
            SubscriptionEndDate = AppTimeZone.TodayInTurkey().AddYears(2),
            UserLimit = 1000
        };
    }

    private static List<Department> BuildDepartments(CompanyPlan plan, Guid companyId)
    {
        return Enumerable.Range(0, plan.Departments)
            .Select(index => new Department
            {
                CompanyId = companyId,
                Name = DepartmentNames[index],
                Floor = index + 1,
                Capacity = 60
            })
            .ToList();
    }

    // ---------- KİŞİLER ----------

    // 1 müdür, 1 İK, her departmana 1 yönetici, kalanlar departmanlara eşit dağılan çalışanlar
    private List<LoadTestPerson> AddPeople(
        CompanyPlan plan,
        Company company,
        List<Department> departments,
        Dictionary<string, Guid> roleIds,
        string passwordHash)
    {
        var people = new List<LoadTestPerson>
        {
            new("mudur", RoleNames.Manager, null),
            new("ik", RoleNames.HumanResources, departments[0].Id)
        };

        for (int index = 0; index < departments.Count; index++)
        {
            people.Add(new LoadTestPerson($"yonetici{index + 1}", RoleNames.DepartmentManager, departments[index].Id));
        }

        for (int employee = 1; people.Count < plan.People; employee++)
        {
            Department department = departments[employee % departments.Count];
            people.Add(new LoadTestPerson($"calisan{employee}", RoleNames.Employee, department.Id));
        }

        for (int index = 0; index < people.Count; index++)
        {
            AddPerson(people[index], index + 1, company, roleIds, passwordHash);
        }

        return people;
    }

    private void AddPerson(LoadTestPerson person, int number, Company company, Dictionary<string, Guid> roleIds, string passwordHash)
    {
        string userName = $"{company.Code}:{person.LoginName}";
        string email = $"{person.LoginName}@{company.Code.ToLowerInvariant()}.local";   // .local hiçbir yere gitmez
        DateTime now = DateTime.UtcNow;

        // UserManager.CreateAsync kişi başına birkaç sorgu çalıştırır; burada onun dolduracağı alanlar elle doldurulur
        context.Users.Add(new AppUser
        {
            Id = person.Id,
            UserName = userName,
            NormalizedUserName = userManager.NormalizeName(userName),
            Email = email,
            NormalizedEmail = userManager.NormalizeEmail(email),
            EmailConfirmed = true,
            PasswordHash = passwordHash,
            SecurityStamp = Guid.NewGuid().ToString("N").ToUpperInvariant(),
            LockoutEnabled = true,
            LoginName = person.LoginName,
            FirstName = Pick(FirstNames),
            LastName = Pick(LastNames),
            Title = person.Role == RoleNames.Employee ? "Uzman" : "Yönetici",
            PhoneNumber = $"+90555000{number:D4}",   // Şirket içinde tek; bu profilde SMS gitmez
            CompanyId = company.Id,
            DepartmentId = person.DepartmentId,
            Status = AccountStatus.Active,
            KvkkAcceptedAt = now,
            KvkkAcceptedVersion = KvkkNotice.CurrentVersion,
            KvkkVersionAcceptedAt = now
        });

        context.UserRoles.Add(new IdentityUserRole<Guid> { UserId = person.Id, RoleId = roleIds[person.Role] });

        context.EmployeeProfiles.Add(new EmployeeProfile
        {
            CompanyId = company.Id,
            UserId = person.Id,
            WorkType = WorkType.FullTime,
            ContractType = ContractType.Indefinite,
            StartDate = AppTimeZone.TodayInTurkey().AddDays(-random.Next(HistoryDays, HistoryDays * 4)),
            AnnualLeaveDays = company.DefaultAnnualLeaveDays
        });
    }

    // ---------- SOHBETLER ----------

    // Mesajların %2'si duyuru, %48'i departman kanalları, %50'si özel sohbetler
    private List<LoadTestConversation> AddChannels(CompanyPlan plan, Guid companyId, List<Department> departments, List<LoadTestPerson> people)
    {
        List<LoadTestPerson> admins = people.Where(p => p.Role is RoleNames.Manager or RoleNames.HumanResources).ToList();

        var general = new Conversation
        {
            CompanyId = companyId,
            Type = ConversationType.CompanyChannel,
            Name = ChannelNames.General,
            Description = ChannelNames.GeneralDescription
        };
        AddConversation(general, people);

        var result = new List<LoadTestConversation> { ToLoadTest(general, admins, plan.MessageShare * 0.02) };

        foreach (Department department in departments)
        {
            var channel = new Conversation
            {
                CompanyId = companyId,
                Type = ConversationType.DepartmentChannel,
                DepartmentId = department.Id,
                Name = ChannelNames.ForDepartment(department.Name),
                Description = ChannelNames.DescriptionForDepartment(department.Name)
            };

            List<LoadTestPerson> team = people.Where(p => p.DepartmentId == department.Id).ToList();
            AddConversation(channel, team.Union(admins));   // Müdür ve İK bütün kanalları görür
            result.Add(ToLoadTest(channel, team, plan.MessageShare * 0.48 / departments.Count));
        }

        return result;
    }

    // Rastgele çiftler: aynı iki kişinin ikinci sohbeti olmaz
    private List<LoadTestConversation> AddDirects(CompanyPlan plan, Guid companyId, List<LoadTestPerson> people)
    {
        int directCount = people.Count * plan.DirectsPerPerson / 2;
        var usedKeys = new HashSet<string>();
        var result = new List<LoadTestConversation>(directCount);

        while (result.Count < directCount)
        {
            LoadTestPerson first = Pick(people);
            LoadTestPerson second = Pick(people);
            string key = DirectKey.For(first.Id, second.Id);
            if (first == second || !usedKeys.Add(key))
            {
                continue;
            }

            var direct = new Conversation { CompanyId = companyId, Type = ConversationType.Direct, DirectKey = key };
            LoadTestPerson[] pair = [first, second];
            AddConversation(direct, pair);

            // Kimi sohbet az, kimi çok konuşur: ortalamanın 0,2 ile 1,8 katı arası
            double share = plan.MessageShare * 0.50 / directCount * (0.2 + 1.6 * random.NextDouble());
            result.Add(ToLoadTest(direct, pair, share));
        }

        return result;
    }

    private void AddConversation(Conversation conversation, IEnumerable<LoadTestPerson> members)
    {
        foreach (LoadTestPerson member in members)
        {
            conversation.Members.Add(new ConversationMember { CompanyId = conversation.CompanyId, UserId = member.Id });
        }

        context.Conversations.Add(conversation);
    }

    // Kanal metni düz, özel sohbetin metni şifreli saklanır (gerçek uygulamadaki gibi)
    private static LoadTestConversation ToLoadTest(Conversation conversation, IEnumerable<LoadTestPerson> senders, double messageShare)
    {
        return new LoadTestConversation(
            conversation.Id,
            conversation.CompanyId,
            conversation.Type == ConversationType.Direct,
            senders.Select(s => s.Id).ToArray(),
            messageShare);
    }

    private T Pick<T>(IReadOnlyList<T> items)
    {
        return items[random.Next(items.Count)];
    }

    // MessageShare: şirketin toplam mesajdaki payı (yaklaşık mesaj sayısı)
    private sealed record CompanyPlan(string Code, string Name, int People, int Departments, int DirectsPerPerson, double MessageShare);

    private sealed record LoadTestPerson(string LoginName, string Role, Guid? DepartmentId)
    {
        public Guid Id { get; } = Guid.CreateVersion7();
    }
}