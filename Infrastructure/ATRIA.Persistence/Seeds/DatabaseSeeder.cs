using ATRIA.Application.Features.Messaging.Helpers;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using ATRIA.Persistence.Context;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ATRIA.Persistence.Seeds;

// Uygulama açılırken veritabanına başlangıç verilerini ekler.
//   - Roller ve eksik kanallar: HER ortamda (canlıda da gerekli).
//   - Test verisi (ABC Yazılım + kullanıcılar): SADECE geliştirmede.
// "Yoksa ekle, varsa dokunma" mantığıyla yazıldı; uygulama her açıldığında güvenle çalışır.
public static class DatabaseSeeder
{
    // Filmdeki örnek şirketin sabit Id'si.
    private static readonly Guid TestCompanyId = Guid.Parse("0193a1b2-0000-7000-8000-000000000001");
    private const string TestCompanyCode = "ABC-4821";

    public static async Task SeedAsync(IServiceProvider serviceProvider, IConfiguration configuration, bool includeDevelopmentData)
    {
        // Seed bir HTTP isteğinin içinde çalışmıyor; AppDbContext ve UserManager "Scoped" servisler.
        // Scoped servisleri istek dışında kullanabilmek için kendimiz geçici bir kapsam (scope) açıyoruz.
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;

        // DEĞİŞTİ: context artık en başta alınıyor; kanallar her ortamda tamamlanıyor ve ona ihtiyaç duyuyor.
        var context = services.GetRequiredService<AppDbContext>();

        // 1) ROLLER (her ortamda)
        var roleManager = services.GetRequiredService<RoleManager<AppRole>>();
        await SeedRolesAsync(roleManager);

        // 2) KANALLAR (her ortamda): her şirketin genel kanalı ve her departmanın kanalı var mı? Eksikse tamamla.
        await EnsureChannelsAsync(context);

        // 3) TEST VERİSİ (sadece geliştirmede)
        if (!includeDevelopmentData)
        {
            return;
        }

        string? password = configuration["DevSeed:Password"];
        if (string.IsNullOrEmpty(password))
        {
            throw new InvalidOperationException("Secrets.json'da 'DevSeed:Password' bulunamadı.");
        }

        var userManager = services.GetRequiredService<UserManager<AppUser>>();

        await SeedDevelopmentDataAsync(context, userManager, password);

        // YENİ: Test verisi yeni departman oluşturduysa (boş veritabanında ilk açılış) onların kanallarını da tamamla.
        // Var olan kanallara dokunmaz; ikinci kez çalışması güvenli.
        await EnsureChannelsAsync(context);
    }

    // Seed'in Yazılım'daki çalışanları: yönetici değiştirme testinde yönetici yapılıp seed'le geri dönebilecek kişiler
    private static readonly string[] SoftwareSeedEmployees = ["ahmet.yilmaz", "ayse.koc"];

    // Kişinin tek rolü bu olsun (Atria'da her kişinin tek rolü var). Zaten öyleyse dokunmaz.
    private static async Task EnsureSingleRoleAsync(UserManager<AppUser> userManager, AppUser user, string role)
    {
        IList<string> roles = await userManager.GetRolesAsync(user);
        if (roles.Count == 1 && roles[0] == role)
        {
            return;
        }

        if (roles.Count > 0)
        {
            await userManager.RemoveFromRolesAsync(user, roles);
        }

        await userManager.AddToRoleAsync(user, role);
    }

    // ---------- ROLLER ----------
    private static async Task SeedRolesAsync(RoleManager<AppRole> roleManager)
    {
        // Rol adı (kodda kullanılan) → ekranda görünen Türkçe ad
        var roles = new Dictionary<string, string>
        {
            { RoleNames.AppOwner, "Uygulama sahibi" },
            { RoleNames.Manager, "Müdür" },
            { RoleNames.HumanResources, "İnsan Kaynakları" },
            { RoleNames.DepartmentManager, "Departman yöneticisi" },
            { RoleNames.Employee, "Çalışan" }
        };

        foreach (var role in roles)
        {
            // Rol zaten varsa atla.
            if (await roleManager.RoleExistsAsync(role.Key))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(new AppRole { Name = role.Key, DisplayName = role.Value });
            if (!result.Succeeded)
            {
                throw new InvalidOperationException($"'{role.Key}' rolü oluşturulamadı.");
            }
        }
    }

    // ---------- TEST VERİSİ ----------
    private static async Task SeedDevelopmentDataAsync(AppDbContext context, UserManager<AppUser> userManager, string password)
    {
        // 1) Şirket: ABC Yazılım (SQL ile eklemiştik; yoksa burada oluşur)
        var company = await context.Companies.FirstOrDefaultAsync(c => c.Code == TestCompanyCode);
        if (company == null)
        {
            company = new Company
            {
                Id = TestCompanyId,
                Name = "ABC Yazılım A.Ş.",
                Code = TestCompanyCode,
                Sector = "Yazılım ve bilişim",
                TaxOffice = "Kadıköy",
                TaxNumber = "4820193756",
                Phone = "0216 000 00 00",
                Email = "info@abcyazilim.com",
                Address = "Rasimpaşa Mah. Söğütlüçeşme Cad. No: 118 Kat: 4, Kadıköy / İstanbul",
                Plan = SubscriptionPlan.Trial,
                Status = CompanyStatus.Active,
                SubscriptionEndDate = new DateOnly(2027, 3, 31),
                UserLimit = 25
            };
            context.Companies.Add(company);
            await context.SaveChangesAsync();
        }

        // 2) Departmanlar: katta departman varsa onu kullan, yoksa filmdeki adla oluştur.
        var software = await GetOrCreateDepartmentAsync(context, company.Id, 3, "Yazılım", 10);
        var finance = await GetOrCreateDepartmentAsync(context, company.Id, 2, "Maliye", 8);
        var admin = await GetOrCreateDepartmentAsync(context, company.Id, 1, "İdari ofis", 6);

        // 3) Kullanıcılar (filmdeki ekip). Kullanıcı adı = LoginName, Identity UserName = "ABC-4821:loginName".
        await CreateUserIfMissingAsync(userManager, password, RoleNames.Manager, company, null,
            "selim.erturk", "Selim", "Ertürk", "Genel Müdür");

        await CreateUserIfMissingAsync(userManager, password, RoleNames.HumanResources, company, admin,
            "gul.kara", "Gül", "Kara", "İK Uzmanı");

        var zeynep = await CreateUserIfMissingAsync(userManager, password, RoleNames.DepartmentManager, company, software,
            "zeynep.arslan", "Zeynep", "Arslan", "Yazılım Ekip Lideri");

        await CreateUserIfMissingAsync(userManager, password, RoleNames.Employee, company, software,
            "ahmet.yilmaz", "Ahmet", "Yılmaz", "Backend Geliştirici");

        await CreateUserIfMissingAsync(userManager, password, RoleNames.Employee, company, software,
            "ayse.koc", "Ayşe", "Koç", "Backend Geliştirici");

        // İlk girişini henüz yapmamış kullanıcı (ilk giriş akışını denemek için). Şifresi = DevSeed şifresi (geçici).
        await CreateUserIfMissingAsync(userManager, password, RoleNames.Employee, company, finance,
            "emre.kilic", "Emre", "Kılıç", "Muhasebe Uzmanı", isFirstLoginPending: true);

        // Uygulama sahibi: şirketi YOK. UserName'inde ":" yok, yani hiçbir şirket kullanıcısıyla karışamaz.
        await CreateUserIfMissingAsync(userManager, password, RoleNames.AppOwner, null, null,
            "burak.ulusoy", "Burak", "Ulusoy", "Uygulama sahibi");


        // 4) Zeynep'i Yazılım departmanının yöneticisi yap (zaten değilse). Bir yönetici değiştirme testinden sonra roller de
        //    geri düzelir: Zeynep Departman yöneticisi, o an yönetici olan seed çalışanı (Ahmet ya da Ayşe) Çalışan.
        //    Seed sadece bu iki kişinin rolüne dokunur; başka bir testte bilerek değiştirilen rollere dokunmaz.
        if (software.ManagerId != zeynep.Id)
        {
            Guid? previousManagerId = software.ManagerId;
            software.ManagerId = zeynep.Id;
            await context.SaveChangesAsync();

            await EnsureSingleRoleAsync(userManager, zeynep, RoleNames.DepartmentManager);

            AppUser? previousManager = previousManagerId is Guid previousId
                ? await userManager.FindByIdAsync(previousId.ToString())
                : null;

            if (previousManager is not null && SoftwareSeedEmployees.Contains(previousManager.LoginName))
            {
                await EnsureSingleRoleAsync(userManager, previousManager, RoleNames.Employee);
            }
        }


        // Test kullanıcılarının özlük kaydı (EmployeeProfile): iş bilgileri ekranı ve yıllık izin hakkı buradan okunur.
        // Kişiler modülünden eklenen herkesin kaydı zaten var; test kullanıcıları seed ile açıldığı için burada eklenir.
        await EnsureEmployeeProfilesAsync(context, company);

        // Açılmış hesapta telefon zorunlu ve şirket içinde tek: telefonu boş olanlara sahte numara (uygulama sahibi dahil)
        await TestPhoneNumbers.FillMissingAsync(context);

    }

    // Şirkette özlük kaydı olmayan kullanıcılara varsayılan bir kayıt ekler. Her açılışta çalışır;
    // kaydı olanlara dokunmaz (İK'nın girdiği değerler korunur).
    private static async Task EnsureEmployeeProfilesAsync(AppDbContext context, Company company)
    {
        // Seed sırasında giriş yapan kullanıcı yok: şirket filtresi kapatılıp şirket elle verilir
        List<Guid> usersWithProfile = await context.EmployeeProfiles
            .IgnoreQueryFilters(new[] { QueryFilterNames.Company })
            .Where(p => p.CompanyId == company.Id)
            .Select(p => p.UserId)
            .ToListAsync();

        List<AppUser> usersWithoutProfile = await context.Users
            .Where(u => u.CompanyId == company.Id && !usersWithProfile.Contains(u.Id))
            .ToListAsync();

        if (usersWithoutProfile.Count == 0)
        {
            return;
        }

        foreach (AppUser user in usersWithoutProfile)
        {
            context.EmployeeProfiles.Add(new EmployeeProfile
            {
                CompanyId = company.Id,
                UserId = user.Id,
                WorkType = WorkType.FullTime,
                ContractType = ContractType.Indefinite,
                AnnualLeaveDays = company.DefaultAnnualLeaveDays
            });
        }

        await context.SaveChangesAsync();
    }

    // Şirketin verilen katındaki departmanı getirir; yoksa oluşturur.
    private static async Task<Department> GetOrCreateDepartmentAsync(AppDbContext context, Guid companyId, int floor, string name, int capacity)
    {
        // DİKKAT: Burada HTTP isteği ve token YOK, yani CurrentCompanyId null. Şirket filtresi açık kalsaydı
        // hiçbir departman bulunamazdı. Bu yüzden SADECE şirket filtresini bilerek kapatıyoruz ve şirketi
        // sorguya kendimiz yazıyoruz. Soft delete filtresi açık kalıyor: silinmiş departmanlar sayılmıyor.
        var department = await context.Departments
            .IgnoreQueryFilters(new[] { QueryFilterNames.Company })
            .FirstOrDefaultAsync(d => d.CompanyId == companyId && d.Floor == floor);

        if (department != null)
        {
            return department;
        }

        department = new Department
        {
            CompanyId = companyId,
            Name = name,
            Floor = floor,
            Capacity = capacity
        };
        context.Departments.Add(department);
        await context.SaveChangesAsync();

        return department;
    }

    // Kullanıcı yoksa oluşturur ve rol atar; varsa olanı döndürür.
    private static async Task<AppUser> CreateUserIfMissingAsync(
        UserManager<AppUser> userManager, string password, string role,
        Company? company, Department? department,
        string loginName, string firstName, string lastName, string title,
        bool isFirstLoginPending = false)
    {
        // Şirketi varsa "KOD:kullanıcıadı", yoksa (uygulama sahibi) sadece kullanıcı adı.
        string userName = company == null ? loginName : $"{company.Code}:{loginName}";

        var existingUser = await userManager.FindByNameAsync(userName);
        if (existingUser != null)
        {
            return existingUser;
        }

        // Test e-postaları gerçek değil (.local uzantısı hiçbir yere gitmez).
        string emailDomain = company == null ? "atria.local" : "abcyazilim.local";

        var user = new AppUser
        {
            UserName = userName,
            LoginName = loginName,
            Email = $"{loginName}@{emailDomain}",
            EmailConfirmed = true,
            FirstName = firstName,
            LastName = lastName,
            Title = title,
            CompanyId = company?.Id,
            DepartmentId = department?.Id,
            // İlk giriş bekleyen test kullanıcısı (Emre) geçici şifreyle başlar, KVKK'yı henüz onaylamamıştır.
            Status = isFirstLoginPending ? AccountStatus.PendingFirstLogin : AccountStatus.Active,
            KvkkAcceptedAt = isFirstLoginPending ? null : DateTime.UtcNow,
            KvkkAcceptedVersion = isFirstLoginPending ? null : KvkkNotice.CurrentVersion,
            KvkkVersionAcceptedAt = isFirstLoginPending ? null : DateTime.UtcNow
        };

        // CreateAsync: şifreyi kurallara göre kontrol eder, hash'ler ve kaydeder.
        var createResult = await userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            string errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"'{userName}' oluşturulamadı: {errors}");
        }

        await userManager.AddToRoleAsync(user, role);
        return user;
    }

    // Eksik kanalları tamamlar. Birden fazla kez çalışması güvenli: var olanı tekrar oluşturmaz.
    // Şirket filtresi kapalı: uygulama açılırken giriş yapmış kullanıcı yok (CurrentCompanyId boş).
    private static async Task EnsureChannelsAsync(AppDbContext context)
    {
        string[] companyFilter = [QueryFilterNames.Company];

        // 1) Her şirketin #genel-duyurular kanalı
        List<Company> companies = await context.Companies.ToListAsync();
        foreach (Company company in companies)
        {
            bool hasGeneral = await context.Conversations
                .IgnoreQueryFilters(companyFilter)
                .AnyAsync(c => c.CompanyId == company.Id && c.Type == ConversationType.CompanyChannel);

            if (!hasGeneral)
            {
                context.Conversations.Add(new Conversation
                {
                    CompanyId = company.Id,
                    Type = ConversationType.CompanyChannel,
                    Name = ChannelNames.General,
                    Description = ChannelNames.GeneralDescription
                });
            }
        }

        // 2) Her departmanın kanalı
        List<Department> departments = await context.Departments.IgnoreQueryFilters(companyFilter).ToListAsync();
        foreach (Department department in departments)
        {
            bool hasChannel = await context.Conversations
                .IgnoreQueryFilters(companyFilter)
                .AnyAsync(c => c.DepartmentId == department.Id && c.Type == ConversationType.DepartmentChannel);

            if (!hasChannel)
            {
                context.Conversations.Add(new Conversation
                {
                    CompanyId = department.CompanyId,
                    Type = ConversationType.DepartmentChannel,
                    DepartmentId = department.Id,
                    Name = ChannelNames.ForDepartment(department.Name),
                    Description = ChannelNames.DescriptionForDepartment(department.Name)
                });
            }
        }

        await context.SaveChangesAsync();
    }
}