using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Messaging.Helpers;
using ATRIA.Application.Features.Reports.Helpers;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using ATRIA.Persistence.Context;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ATRIA.Persistence.Seeds;

// SADECE GELİŞTİRME: raporları gerçekçi veriyle görmek için örnek veri. Kararlar: proje notları,
// "Örnek veri kararları (16 Aralık 2026)". Uç: POST / DELETE /api/dev/demo-activity (sadece geliştirmede, müdür).
//
// Ne üretir (son 30 gün, dünden geriye; bugüne dokunmaz):
//   - 10 örnek çalışan (kullanıcı adı "demo." ile başlar, şifre seed şifresi), departman yöneticisi boşsa yönetici olur.
//   - Ham aktiflik kayıtları (ActivityEvents): örnek kişilere ve gerçek kişilere (aktif hesaplar). Raporlar bu kayıtlardan
//     gerçek hesapla çıkar; özet işareti sıfırlanır, gece özet işi çalışınca özetler oluşur.
//   - Örnek kişilere: bitmiş toplantılar (katılımcılarıyla), birebir görüşmeler, izinler, kişisel görevler.
// Gerçek kişilerin izin ve görevlerine dokunulmaz. Rastgelelik sabit tohumlu: aynı gün çalıştırılınca aynı veri çıkar.
//
// Ayırt etme: örnek kişiler kullanıcı adından ("KOD:demo."), gerçek kişilere eklenen örnek aktiflik TAM SANİYEDEN
// (gerçek kayıtlar DateTime.UtcNow ile yazılır, tam saniyeye denk gelmez). Silme bu ikisine göre yapılır.
public class DemoDataService(
    AppDbContext context,
    UserManager<AppUser> userManager,
    IReportReadService reportReadService) : IDemoDataService
{
    public const string LoginPrefix = "demo.";

    private const int DayCount = 30;
    private const int RandomSeed = 4821;
    private const string MeetingTitlePrefix = "Örnek · ";
    private static readonly string[] CompanyFilter = [QueryFilterNames.Company];

    // Seed'deki departmanlar katlarıyla bulunur: 1 İdari ofis, 2 Maliye, 3 Yazılım
    private const int AdminFloor = 1;
    private const int FinanceFloor = 2;
    private const int SoftwareFloor = 3;

    private static readonly DemoPersonInfo[] DemoPeople =
    [
        new("demo.derya.ucar", "Derya", "Uçar", "Mali İşler Yöneticisi", FinanceFloor, true),
        new("demo.hasan.celik", "Hasan", "Çelik", "Muhasebe Uzmanı", FinanceFloor, false),
        new("demo.merve.aydin", "Merve", "Aydın", "Finans Analisti", FinanceFloor, false),
        new("demo.can.ozturk", "Can", "Öztürk", "Muhasebe Uzmanı", FinanceFloor, false),
        new("demo.okan.yildiz", "Okan", "Yıldız", "İdari İşler Yöneticisi", AdminFloor, true),
        new("demo.elif.sahin", "Elif", "Şahin", "Ofis Yöneticisi", AdminFloor, false),
        new("demo.burcu.demir", "Burcu", "Demir", "Satın Alma Uzmanı", AdminFloor, false),
        new("demo.mert.kaya", "Mert", "Kaya", "Frontend Geliştirici", SoftwareFloor, false),
        new("demo.selin.yurt", "Selin", "Yurt", "Test Mühendisi", SoftwareFloor, false),
        new("demo.emir.aksoy", "Emir", "Aksoy", "DevOps Mühendisi", SoftwareFloor, false)
    ];

    // Departmana göre toplantı adları ve görevler (gerçekçi görünsün)
    private static readonly Dictionary<int, string[]> MeetingTitles = new()
    {
        [SoftwareFloor] = ["Sprint planlama", "Kod gözden geçirme", "Hata ayıklama oturumu", "Sürüm hazırlığı"],
        [FinanceFloor] = ["Ay sonu kapanış", "Bütçe gözden geçirme", "Fatura mutabakatı", "Nakit akışı toplantısı"],
        [AdminFloor] = ["Ofis düzeni", "Satın alma planı", "Tedarikçi değerlendirmesi", "Etkinlik hazırlığı"]
    };

    private static readonly Dictionary<int, string[]> TaskTitles = new()
    {
        [SoftwareFloor] = ["Giriş ekranı hatasını düzelt", "Birim testlerini tamamla", "Sunucu loglarını incele", "Sürüm notlarını yaz"],
        [FinanceFloor] = ["Kasım mutabakatını tamamla", "KDV beyannamesi hazırlığı", "Tedarikçi ödemeleri listesi", "Bütçe sapma raporu"],
        [AdminFloor] = ["Ofis malzemesi siparişi", "Toplantı odası düzeni", "Ziyaretçi kayıtlarını güncelle", "Kargo anlaşmasını yenile"]
    };

    // Toplantı başlangıç saatleri (öğle arasına denk gelmez)
    private static readonly TimeOnly[] MeetingSlots =
        [new(10, 0), new(10, 30), new(11, 0), new(14, 0), new(14, 30), new(15, 0), new(16, 0)];

    // =====================================================================
    // ÜRET
    // =====================================================================

    public async Task<DemoDataResult> GenerateAsync(Guid companyId, string password, CancellationToken cancellationToken = default)
    {
        Company company = await context.Companies.FirstAsync(c => c.Id == companyId, cancellationToken);
        DateOnly today = AppTimeZone.TodayInTurkey();
        DateOnly from = today.AddDays(-DayCount);
        DateOnly to = today.AddDays(-1);
        var random = new Random(RandomSeed);

        // Hepsi ya da hiçbiri: yarıda kalırsa veritabanı ilk hâline döner
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        // 1) Temiz başlangıç: eski örnek veri
        await RemoveCoreAsync(company, today, cancellationToken);

        // 2) Departmanlar (seed'deki katlar) ve şirketin günleri
        Dictionary<int, Department> departments = await LoadSeedDepartmentsAsync(company, cancellationToken);
        Dictionary<Guid, int> floorOfDepartment = departments.ToDictionary(d => d.Value.Id, d => d.Key);

        IReadOnlyDictionary<DateOnly, HolidayDay> holidays = await reportReadService.GetHolidaysBetweenAsync(
            company.Id, from, today.AddDays(21), cancellationToken);
        ReportWorkDay CompanyDay(DateOnly date) => ReportWorkDayRules.ForCompany(company, date, holidays.GetValueOrDefault(date));

        // 3) Örnek kişiler
        List<Person> demoPersons = await CreateDemoPeopleAsync(company, departments, password, today, random, cancellationToken);

        // 4) Gerçek kişiler (sadece aktiflik): aktif hesaplar, örnekler hariç
        string demoUserNamePrefix = $"{company.Code}:{LoginPrefix}";
        List<AppUser> realUsers = await context.Users
            .Where(u => u.CompanyId == company.Id
                        && u.Status == AccountStatus.Active
                        && !u.UserName!.StartsWith(demoUserNamePrefix))
            .ToListAsync(cancellationToken);
        List<Person> realPersons = realUsers
            .Select(u =>
            {
                int floor = u.DepartmentId is Guid departmentId ? floorOfDepartment.GetValueOrDefault(departmentId) : 0;
                return new Person(u, floor, isDemo: false, StyleFor(floor, random));
            })
            .ToList();

        // 5) Örnek izinler (aktiflik bunlara göre üretilir: izinli gün boş, yarım günde sadece çalıştığı yarı)
        int leaveCount = await CreateLeavesAsync(company, demoPersons, CompanyDay, today, from, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        // 6) Herkesin çalıştığı günler (izin düşülmüş) ve gelmediği günler
        List<Person> everyone = [.. demoPersons, .. realPersons];
        IReadOnlyList<LeaveRangeRow> leaves = await reportReadService.GetApprovedLeavesBetweenAsync(
            company.Id, everyone.Select(p => p.User.Id).ToList(), from, to, cancellationToken);
        IReadOnlyDictionary<Guid, DateOnly> hireDates = await reportReadService.GetEmploymentStartDatesAsync(
            company.Id, everyone.Select(p => p.User.Id).ToList(), cancellationToken);

        for (DateOnly date = from; date <= to; date = date.AddDays(1))
        {
            ReportWorkDay companyDay = CompanyDay(date);
            if (!companyDay.IsWorkDay)
            {
                continue;
            }

            foreach (Person person in everyone)
            {
                if (hireDates.TryGetValue(person.User.Id, out DateOnly hired) && hired > date)
                {
                    continue;
                }

                List<UserLeaveDay> dayLeaves = leaves
                    .Where(l => l.UserId == person.User.Id && l.StartDate <= date && l.EndDate >= date)
                    .Select(l => new UserLeaveDay(l.UserId, l.HalfDay, l.Type))
                    .ToList();
                ReportWorkDay userDay = ReportWorkDayRules.ForUser(companyDay, ReportWorkDayRules.MergeLeaves(person.User.Id, dayLeaves));
                if (!userDay.IsWorkDay)
                {
                    continue;
                }

                person.Days[date] = userDay;

                // Ayda 1-2 gün gelmeyen (izinsiz): o gün hiç kayıt yok
                if (userDay.HalfDayLeave is null && random.NextDouble() < 0.04)
                {
                    person.Absent.Add(date);
                }
            }
        }

        // 7) Toplantılar ve görüşmeler (sadece örnek kişiler)
        int meetingCount = CreateMeetings(company, departments, demoPersons, from, to, random);
        int callCount = await CreateCallsAsync(company, demoPersons, from, to, random, cancellationToken);

        // 8) Aktiflik: toplantı ve görüşme saatlerinde kişi çevrimiçi, uzakta araları bunlara denk gelmez
        int eventCount = 0;
        foreach (Person person in everyone)
        {
            foreach ((DateOnly date, ReportWorkDay day) in person.Days)
            {
                if (person.Absent.Contains(date))
                {
                    continue;
                }

                List<ActivityEvent> events = BuildDayEvents(company.Id, person, date, day, random);
                context.ActivityEvents.AddRange(events);
                eventCount += events.Count;
            }
        }

        // 9) Kişisel görevler (sadece örnek kişiler)
        int taskCount = CreateTasks(company, demoPersons, from, today, random);

        // 10) Özet işareti sıfırlanır: gece özet işi son 31 günü baştan özetler
        company.ActivitySummarizedThrough = null;

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new DemoDataResult(
            from,
            to,
            demoPersons.Count,
            everyone.Count(p => p.Days.Count > 0),
            eventCount,
            meetingCount,
            callCount,
            leaveCount,
            taskCount);
    }

    // =====================================================================
    // SİL
    // =====================================================================

    public async Task<DemoDataResult> RemoveAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        Company company = await context.Companies.FirstAsync(c => c.Id == companyId, cancellationToken);
        DateOnly today = AppTimeZone.TodayInTurkey();

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        DemoDataResult removed = await RemoveCoreAsync(company, today, cancellationToken);

        company.ActivitySummarizedThrough = null;
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return removed;
    }

    // Örnek kişiler ve onlara ait her şey + gerçek kişilere eklenen örnek aktiflik. Silme sırası yabancı anahtarlara göre
    // (hepsi Restrict). ExecuteDelete: gerçek silme (soft delete değil), filtreler kapalı.
    private async Task<DemoDataResult> RemoveCoreAsync(Company company, DateOnly today, CancellationToken cancellationToken)
    {
        Guid companyId = company.Id;
        string demoUserNamePrefix = $"{company.Code}:{LoginPrefix}";

        List<Guid> demo = await context.Users
            .Where(u => u.CompanyId == companyId && u.UserName!.StartsWith(demoUserNamePrefix))
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

        // Gerçek kişilere eklenen örnek aktiflik: tam saniyeli kayıtlar (saklama süresi kadar geriye bakılır)
        DateTime cleanupFromUtc = AppTimeZone.TurkeyDayStartUtc(today.AddDays(-Math.Max(company.ActivityRetentionDays, DayCount + 1)));
        DateTime cleanupToUtc = AppTimeZone.TurkeyDayStartUtc(today);
        var candidates = await context.ActivityEvents
            .IgnoreQueryFilters()
            .Where(e => e.CompanyId == companyId
                        && !demo.Contains(e.UserId)
                        && e.OccurredAt >= cleanupFromUtc
                        && e.OccurredAt < cleanupToUtc)
            .Select(e => new { e.Id, e.OccurredAt })
            .ToListAsync(cancellationToken);
        List<Guid> generatedEventIds = candidates
            .Where(e => e.OccurredAt.Ticks % TimeSpan.TicksPerSecond == 0)
            .Select(e => e.Id)
            .ToList();

        int eventCount = 0;
        foreach (Guid[] chunk in generatedEventIds.Chunk(5000))
        {
            eventCount += await context.ActivityEvents.IgnoreQueryFilters()
                .Where(e => chunk.Contains(e.Id))
                .ExecuteDeleteAsync(cancellationToken);
        }

        if (demo.Count == 0)
        {
            return new DemoDataResult(DateOnly.FromDateTime(AppTimeZone.ToTurkeyTime(cleanupFromUtc)), today.AddDays(-1), 0, 0, eventCount, 0, 0, 0, 0);
        }

        // Örnek kişilerin kayıtları
        List<Guid> meetingIds = await context.Meetings.IgnoreQueryFilters()
            .Where(m => demo.Contains(m.OwnerId) || demo.Contains(m.CreatedById))
            .Select(m => m.Id).ToListAsync(cancellationToken);
        List<Guid> taskIds = await context.WorkTasks.IgnoreQueryFilters()
            .Where(t => demo.Contains(t.AssigneeId)
                        || (t.AssignedById != null && demo.Contains(t.AssignedById.Value))
                        || (t.MeetingId != null && meetingIds.Contains(t.MeetingId.Value)))
            .Select(t => t.Id).ToListAsync(cancellationToken);
        List<Guid> leaveIds = await context.LeaveRequests.IgnoreQueryFilters()
            .Where(l => demo.Contains(l.UserId))
            .Select(l => l.Id).ToListAsync(cancellationToken);
        List<Guid> callIds = await context.Calls.IgnoreQueryFilters()
            .Where(c => demo.Contains(c.CallerId) || demo.Contains(c.CalleeId))
            .Select(c => c.Id).ToListAsync(cancellationToken);
        List<Guid> conversationIds = await context.Conversations.IgnoreQueryFilters()
            .Where(c => c.Type == ConversationType.Direct && c.Members.Any(m => demo.Contains(m.UserId)))
            .Select(c => c.Id).ToListAsync(cancellationToken);
        List<Guid> messageIds = await context.Messages.IgnoreQueryFilters()
            .Where(m => (m.SenderId != null && demo.Contains(m.SenderId.Value))
                        || conversationIds.Contains(m.ConversationId)
                        || (m.CallId != null && callIds.Contains(m.CallId.Value)))
            .Select(m => m.Id).ToListAsync(cancellationToken);

        // Mesajlar (örnek kişiler kendi hesaplarıyla yazdıysa)
        await context.MessageReactions.IgnoreQueryFilters()
            .Where(r => messageIds.Contains(r.MessageId) || demo.Contains(r.UserId)).ExecuteDeleteAsync(cancellationToken);
        await context.MessageAttachments.IgnoreQueryFilters()
            .Where(a => messageIds.Contains(a.MessageId)).ExecuteDeleteAsync(cancellationToken);
        await context.Messages.IgnoreQueryFilters()
            .Where(m => m.ReplyToMessageId != null && messageIds.Contains(m.ReplyToMessageId.Value))
            .ExecuteUpdateAsync(setters => setters.SetProperty(m => m.ReplyToMessageId, (Guid?)null), cancellationToken);
        await context.Messages.IgnoreQueryFilters()
            .Where(m => messageIds.Contains(m.Id)).ExecuteDeleteAsync(cancellationToken);

        // Toplantılar ve görevler
        await context.MeetingMessages.IgnoreQueryFilters()
            .Where(m => meetingIds.Contains(m.MeetingId) || demo.Contains(m.SenderId)).ExecuteDeleteAsync(cancellationToken);
        await context.WorkTaskHistories.IgnoreQueryFilters()
            .Where(h => taskIds.Contains(h.WorkTaskId) || (h.ActorId != null && demo.Contains(h.ActorId.Value))).ExecuteDeleteAsync(cancellationToken);
        int taskCount = await context.WorkTasks.IgnoreQueryFilters()
            .Where(t => taskIds.Contains(t.Id)).ExecuteDeleteAsync(cancellationToken);
        await context.MeetingParticipants.IgnoreQueryFilters()
            .Where(p => meetingIds.Contains(p.MeetingId) || demo.Contains(p.UserId)).ExecuteDeleteAsync(cancellationToken);
        await context.MeetingSummaries.IgnoreQueryFilters()
    .Where(s => meetingIds.Contains(s.MeetingId)).ExecuteDeleteAsync(cancellationToken);
        await context.MeetingNoteParts.IgnoreQueryFilters()
    .Where(p => meetingIds.Contains(p.MeetingId) || demo.Contains(p.UserId)).ExecuteDeleteAsync(cancellationToken);
        await context.MeetingNoteConsents.IgnoreQueryFilters()
    .Where(c => meetingIds.Contains(c.MeetingId) || demo.Contains(c.UserId)).ExecuteDeleteAsync(cancellationToken);
        await context.MeetingNoteSessions.IgnoreQueryFilters()
            .Where(s => meetingIds.Contains(s.MeetingId)).ExecuteDeleteAsync(cancellationToken);
        int meetingCount = await context.Meetings.IgnoreQueryFilters()
            .Where(m => meetingIds.Contains(m.Id)).ExecuteDeleteAsync(cancellationToken);

        // Görüşmeler ve özel sohbetler
        int callCount = await context.Calls.IgnoreQueryFilters()
            .Where(c => callIds.Contains(c.Id)).ExecuteDeleteAsync(cancellationToken);
        await context.ConversationMembers.IgnoreQueryFilters()
            .Where(m => conversationIds.Contains(m.ConversationId) || demo.Contains(m.UserId)).ExecuteDeleteAsync(cancellationToken);
        await context.Conversations.IgnoreQueryFilters()
            .Where(c => conversationIds.Contains(c.Id)).ExecuteDeleteAsync(cancellationToken);

        // İzinler ve özlük
        await context.LeaveRequestHistories.IgnoreQueryFilters()
            .Where(h => leaveIds.Contains(h.LeaveRequestId) || demo.Contains(h.ActorId)).ExecuteDeleteAsync(cancellationToken);
        int leaveCount = await context.LeaveRequests.IgnoreQueryFilters()
            .Where(l => leaveIds.Contains(l.Id)).ExecuteDeleteAsync(cancellationToken);
        await context.LeaveBalanceAdjustments.IgnoreQueryFilters()
            .Where(a => demo.Contains(a.UserId) || demo.Contains(a.AdjustedById)).ExecuteDeleteAsync(cancellationToken);
        await context.LeaveEntitlementChanges.IgnoreQueryFilters()
            .Where(c => demo.Contains(c.UserId) || demo.Contains(c.ChangedById)).ExecuteDeleteAsync(cancellationToken);
        await context.EmployeeDocuments.IgnoreQueryFilters()
            .Where(d => demo.Contains(d.UserId) || demo.Contains(d.UploadedById)).ExecuteDeleteAsync(cancellationToken);
        await context.EmployeeProfiles.IgnoreQueryFilters()
            .Where(p => demo.Contains(p.UserId)).ExecuteDeleteAsync(cancellationToken);

        // Aktiflik ve oturumlar
        await context.ActivityDailySummaries.IgnoreQueryFilters()
            .Where(s => demo.Contains(s.UserId)).ExecuteDeleteAsync(cancellationToken);
        eventCount += await context.ActivityEvents.IgnoreQueryFilters()
            .Where(e => demo.Contains(e.UserId)).ExecuteDeleteAsync(cancellationToken);
        await context.RefreshTokens.IgnoreQueryFilters()
            .Where(t => demo.Contains(t.UserId)).ExecuteDeleteAsync(cancellationToken);

        // Yöneticisi örnek kişi olan departmanlar yöneticisiz kalır
        await context.Departments.IgnoreQueryFilters()
            .Where(d => d.ManagerId != null && demo.Contains(d.ManagerId.Value))
            .ExecuteUpdateAsync(setters => setters.SetProperty(d => d.ManagerId, (Guid?)null), cancellationToken);

        await context.Notifications
            .Where(n => demo.Contains(n.UserId)).ExecuteDeleteAsync(cancellationToken);

        // Kullanıcılar ve Identity kayıtları
        await context.UserRoles.Where(r => demo.Contains(r.UserId)).ExecuteDeleteAsync(cancellationToken);
        await context.UserClaims.Where(c => demo.Contains(c.UserId)).ExecuteDeleteAsync(cancellationToken);
        await context.UserLogins.Where(l => demo.Contains(l.UserId)).ExecuteDeleteAsync(cancellationToken);
        await context.UserTokens.Where(t => demo.Contains(t.UserId)).ExecuteDeleteAsync(cancellationToken);
        int peopleCount = await context.Users.Where(u => demo.Contains(u.Id)).ExecuteDeleteAsync(cancellationToken);

        return new DemoDataResult(
            DateOnly.FromDateTime(AppTimeZone.ToTurkeyTime(cleanupFromUtc)),
            today.AddDays(-1),
            peopleCount,
            0,
            eventCount,
            meetingCount,
            callCount,
            leaveCount,
            taskCount);
    }

    // =====================================================================
    // KİŞİLER
    // =====================================================================

    private async Task<Dictionary<int, Department>> LoadSeedDepartmentsAsync(Company company, CancellationToken cancellationToken)
    {
        List<Department> departments = await context.Departments
            .IgnoreQueryFilters(CompanyFilter)
            .Where(d => d.CompanyId == company.Id && d.Floor >= AdminFloor && d.Floor <= SoftwareFloor)
            .ToListAsync(cancellationToken);

        // Aynı katta birden fazla departman varsa seed'in açtığı (en eski) alınır
        return departments
            .GroupBy(d => d.Floor)
            .ToDictionary(g => g.Key, g => g.OrderBy(d => d.CreatedAt).First());
    }

    private async Task<List<Person>> CreateDemoPeopleAsync(
        Company company, Dictionary<int, Department> departments, string password, DateOnly today, Random random,
        CancellationToken cancellationToken)
    {
        var persons = new List<Person>();

        foreach (DemoPersonInfo info in DemoPeople)
        {
            Department? department = departments.GetValueOrDefault(info.Floor);

            // Departmanın yöneticisi yoksa örnek yönetici olur; varsa (Yazılım'da Zeynep) dokunulmaz
            bool becomesManager = info.ManagesDepartment && department is not null && department.ManagerId is null;

            var user = new AppUser
            {
                UserName = $"{company.Code}:{info.Login}",
                LoginName = info.Login,
                Email = $"{info.Login}@demo.local",
                EmailConfirmed = true,
                FirstName = info.FirstName,
                LastName = info.LastName,
                Title = info.Title,
                CompanyId = company.Id,
                DepartmentId = department?.Id,
                Status = AccountStatus.Active,
                KvkkAcceptedAt = DateTime.UtcNow,
                KvkkAcceptedVersion = KvkkNotice.CurrentVersion,
                KvkkVersionAcceptedAt = DateTime.UtcNow
            };

            IdentityResult created = await userManager.CreateAsync(user, password);
            if (!created.Succeeded)
            {
                string errors = string.Join(", ", created.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Örnek kişi '{info.Login}' oluşturulamadı: {errors}");
            }

            IdentityResult roleAdded = await userManager.AddToRoleAsync(user, becomesManager ? RoleNames.DepartmentManager : RoleNames.Employee);
            if (!roleAdded.Succeeded)
            {
                throw new InvalidOperationException($"Örnek kişi '{info.Login}' rolü verilemedi.");
            }

            if (becomesManager)
            {
                department!.ManagerId = user.Id;
            }

            // Özlük: işe başlama 1-2 yıl önce (raporda "kayıt yok" günleri çıkmasın)
            context.EmployeeProfiles.Add(new EmployeeProfile
            {
                CompanyId = company.Id,
                UserId = user.Id,
                StartDate = today.AddDays(-(400 + random.Next(300))),
                WorkType = WorkType.FullTime,
                ContractType = ContractType.Indefinite,
                AnnualLeaveDays = company.DefaultAnnualLeaveDays
            });

            persons.Add(new Person(user, info.Floor, isDemo: true, StyleFor(info.Floor, random)) { Login = info.Login });
        }

        await context.SaveChangesAsync(cancellationToken);

        // Örnek kişilerin de birer (sahte) cep telefonu olsun: açılmış hesapta telefon zorunlu
        await TestPhoneNumbers.FillMissingAsync(context, cancellationToken);
        return persons;
    }

    // Departmanın havası + kişinin kendi alışkanlığı: geliş, çıkış (dakika, mesaiye göre) ve "uzakta" sıklığı
    private static Style StyleFor(int floor, Random random)
    {
        (double arrival, double departure, double away) = floor switch
        {
            SoftwareFloor => (4.0, 14.0, 0.8),     // Biraz geç gelir, geç çıkar, az ara verir
            FinanceFloor => (-5.0, 2.0, 1.0),      // Dakik
            AdminFloor => (8.0, -14.0, 1.35),      // Daha çok ayakta, erken çıkar
            _ => (0.0, 0.0, 1.0)
        };

        return new Style(
            arrival + random.Next(-6, 7),
            departure + random.Next(-8, 9),
            away * (0.8 + random.NextDouble() * 0.4));
    }

    // =====================================================================
    // İZİNLER (sadece örnek kişiler)
    // =====================================================================

    private async Task<int> CreateLeavesAsync(
        Company company, List<Person> demoPersons, Func<DateOnly, ReportWorkDay> companyDay, DateOnly today, DateOnly from,
        CancellationToken cancellationToken)
    {
        // Onaylayanlar: kişinin departman yöneticisi ve İK (yoksa müdür)
        AppUser? humanResources = await FindUserInRoleAsync(company.Id, RoleNames.HumanResources, cancellationToken)
                                  ?? await FindUserInRoleAsync(company.Id, RoleNames.Manager, cancellationToken);
        Dictionary<Guid, Guid?> managerOfDepartment = await context.Departments
            .IgnoreQueryFilters(CompanyFilter)
            .Where(d => d.CompanyId == company.Id)
            .ToDictionaryAsync(d => d.Id, d => d.ManagerId, cancellationToken);
        List<Guid> managerIds = managerOfDepartment.Values.Where(id => id is not null).Select(id => id!.Value).Distinct().ToList();
        Dictionary<Guid, AppUser> managers = await context.Users
            .Where(u => managerIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, cancellationToken);

        // (kişi, tür, başlangıç, iş günü sayısı, yarım gün, durum, açıklama)
        var plans = new (string Login, LeaveType Type, DateOnly Start, int WorkDays, HalfDayPart? HalfDay, LeaveStatus Status, string? Reason)[]
        {
            ("demo.hasan.celik", LeaveType.Annual, today, 2, null, LeaveStatus.Approved, "Aile ziyareti"),
            ("demo.elif.sahin", LeaveType.Annual, from.AddDays(6), 3, null, LeaveStatus.Approved, "Yıllık izin"),
            ("demo.merve.aydin", LeaveType.Sick, from.AddDays(15), 2, null, LeaveStatus.Approved, "Grip"),
            ("demo.burcu.demir", LeaveType.Excuse, today.AddDays(-6), 1, null, LeaveStatus.Approved, "Resmî işlem"),
            ("demo.mert.kaya", LeaveType.Annual, today.AddDays(-4), 1, HalfDayPart.Afternoon, LeaveStatus.Approved, null),
            ("demo.selin.yurt", LeaveType.Annual, today.AddDays(7), 2, null, LeaveStatus.PendingManager, "Kısa tatil"),
            ("demo.can.ozturk", LeaveType.Excuse, today.AddDays(3), 1, null, LeaveStatus.PendingHumanResources, "Taşınma")
        };

        int count = 0;
        foreach (var plan in plans)
        {
            Person? person = demoPersons.FirstOrDefault(p => p.Login == plan.Login);
            if (person is null)
            {
                continue;
            }

            DateOnly start = NextWorkDay(plan.Start, companyDay);
            DateOnly end = start;
            for (int i = 1; i < plan.WorkDays; i++)
            {
                end = NextWorkDay(end.AddDays(1), companyDay);
            }

            var leave = new LeaveRequest
            {
                CompanyId = company.Id,
                UserId = person.User.Id,
                Type = plan.Type,
                StartDate = start,
                EndDate = end,
                HalfDay = plan.HalfDay,
                Days = plan.HalfDay is null ? plan.WorkDays : 0.5m,
                Reason = plan.Reason,
                Status = plan.Status
            };

            // Geçmiş: talep, yönetici onayı, İK onayı (durumuna kadar)
            leave.History.Add(History(leave, LeaveAction.Submitted, person.User, RoleNames.Employee));

            AppUser? manager = person.User.DepartmentId is Guid departmentId
                               && managerOfDepartment.GetValueOrDefault(departmentId) is Guid managerId
                               && managerId != person.User.Id
                ? managers.GetValueOrDefault(managerId)
                : null;

            if (plan.Status is LeaveStatus.PendingHumanResources or LeaveStatus.Approved && manager is not null)
            {
                leave.History.Add(History(leave, LeaveAction.ManagerApproved, manager, RoleNames.DepartmentManager, "Uygun."));
            }

            if (plan.Status == LeaveStatus.Approved && humanResources is not null)
            {
                leave.History.Add(History(leave, LeaveAction.HumanResourcesApproved, humanResources, RoleNames.HumanResources));
            }

            context.LeaveRequests.Add(leave);
            count++;
        }

        return count;
    }

    private static LeaveRequestHistory History(LeaveRequest leave, LeaveAction action, AppUser actor, string role, string? note = null)
    {
        return new LeaveRequestHistory
        {
            CompanyId = leave.CompanyId,
            LeaveRequestId = leave.Id,
            Action = action,
            ActorId = actor.Id,
            ActorName = actor.FullName,
            ActorRole = role,
            Note = note
        };
    }

    private async Task<AppUser?> FindUserInRoleAsync(Guid companyId, string role, CancellationToken cancellationToken)
    {
        return await context.Users
            .Where(u => u.CompanyId == companyId
                        && u.Status == AccountStatus.Active
                        && context.UserRoles.Any(ur => ur.UserId == u.Id
                                                       && context.Roles.Any(r => r.Id == ur.RoleId && r.Name == role)))
            .OrderBy(u => u.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static DateOnly NextWorkDay(DateOnly date, Func<DateOnly, ReportWorkDay> companyDay)
    {
        DateOnly day = date;
        for (int i = 0; i < 14 && !companyDay(day).IsWorkDay; i++)
        {
            day = day.AddDays(1);
        }

        return day;
    }

    // =====================================================================
    // TOPLANTILAR VE GÖRÜŞMELER (sadece örnek kişiler)
    // =====================================================================

    private int CreateMeetings(
        Company company, Dictionary<int, Department> departments, List<Person> demoPersons, DateOnly from, DateOnly to, Random random)
    {
        int count = 0;

        // Ayda bir genel değerlendirme (kapasiteye dayanan toplantı): dönemin ikinci yarısında, örnek kişilerin hiçbirinin
        // izinli ya da yarım gün izinli olmadığı ilk çarşamba. O gün kimse "gelmedi" sayılmaz.
        DateOnly? allHandsDate = null;
        for (DateOnly date = from.AddDays(14); date <= to && allHandsDate is null; date = date.AddDays(1))
        {
            if (date.DayOfWeek == DayOfWeek.Wednesday
                && demoPersons.All(p => p.Days.TryGetValue(date, out ReportWorkDay? day) && day.HalfDayLeave is null))
            {
                allHandsDate = date;
                demoPersons.ForEach(p => p.Absent.Remove(date));
            }
        }

        for (DateOnly date = from; date <= to; date = date.AddDays(1))
        {
            List<Person> present = demoPersons.Where(p => p.IsAvailable(date)).ToList();
            if (present.Count < 2)
            {
                continue;
            }

            if (date == allHandsDate)
            {
                List<Person> attendees = present.Take(company.MeetingCapacity).ToList();
                Person owner = attendees.FirstOrDefault(p => p.Login == "demo.derya.ucar") ?? attendees[0];
                if (TryAddMeeting(company, MeetingType.Company, null, "Aylık genel değerlendirme", owner, attendees, date, new TimeOnly(15, 0), 60, random))
                {
                    count++;
                }
            }

            // Pazartesi: haftalık koordinasyon (yöneticiler ve birkaç kişi)
            if (date.DayOfWeek == DayOfWeek.Monday)
            {
                Person? owner = present.FirstOrDefault(p => p.Login is "demo.okan.yildiz" or "demo.derya.ucar");
                if (owner is not null)
                {
                    List<Person> attendees = [owner, .. present.Where(p => p != owner).OrderBy(_ => random.Next()).Take(3 + random.Next(4))];
                    if (TryAddMeeting(company, MeetingType.Company, null, "Haftalık koordinasyon", owner, attendees, date, new TimeOnly(10, 0), 45 + random.Next(16), random))
                    {
                        count++;
                    }
                }
            }

            // Departman toplantıları: çoğu gün bir, bazen iki
            int departmentMeetings = (random.NextDouble() < 0.7 ? 1 : 0) + (random.NextDouble() < 0.2 ? 1 : 0);
            for (int i = 0; i < departmentMeetings; i++)
            {
                int floor = new[] { SoftwareFloor, FinanceFloor, AdminFloor }[random.Next(3)];
                if (!departments.TryGetValue(floor, out Department? department))
                {
                    continue;
                }

                List<Person> members = present.Where(p => p.Floor == floor).ToList();
                if (members.Count < 2)
                {
                    continue;
                }

                Person owner = members.FirstOrDefault(p => p.User.Id == department.ManagerId) ?? members[random.Next(members.Count)];
                List<Person> attendees = [owner, .. members.Where(p => p != owner && random.NextDouble() < 0.85)];
                if (attendees.Count < 2)
                {
                    attendees.Add(members.First(p => p != owner));
                }

                string[] titles = MeetingTitles[floor];
                TimeOnly slot = MeetingSlots[random.Next(MeetingSlots.Length)];
                if (TryAddMeeting(company, MeetingType.Department, department.Id, titles[random.Next(titles.Length)], owner, attendees, date, slot, 25 + random.Next(30), random))
                {
                    count++;
                }
            }
        }

        return count;
    }

    // Toplantı herkesin mesaisine sığıyor ve kimsenin başka işiyle çakışmıyorsa ekler
    private bool TryAddMeeting(
        Company company, MeetingType type, Guid? departmentId, string title, Person owner, List<Person> attendees,
        DateOnly date, TimeOnly slot, int minutes, Random random)
    {
        DateTime start = Whole(AppTimeZone.TurkeyTimeToUtc(date, slot).AddSeconds(random.Next(0, 120)));
        DateTime end = Whole(start.AddMinutes(minutes).AddSeconds(random.Next(0, 60)));

        if (attendees.Any(p => !p.Fits(date, start, end) || !p.IsFree(start, end)))
        {
            return false;
        }

        var meeting = new Meeting
        {
            CompanyId = company.Id,
            Title = MeetingTitlePrefix + title,
            Type = type,
            DepartmentId = departmentId,
            CreatedById = owner.User.Id,
            OwnerId = owner.User.Id,
            Status = MeetingStatus.Ended,
            Capacity = company.MeetingCapacity,
            StartedAt = start,
            EndedAt = end,
            EndReason = MeetingEndReason.EndedByOwner
        };

        foreach (Person person in attendees)
        {
            bool isOwner = person == owner;
            DateTime joined = isOwner ? start : Whole(start.AddSeconds(random.Next(10, 240)));
            DateTime left = isOwner ? end : Whole(end.AddSeconds(-random.Next(0, 180)));

            meeting.Participants.Add(new MeetingParticipant
            {
                CompanyId = company.Id,
                UserId = person.User.Id,
                Status = MeetingParticipantStatus.Admitted,
                InvitedById = isOwner ? null : owner.User.Id,
                IsConnected = false,
                FirstJoinedAt = joined,
                LastJoinedAt = joined,
                LastLeftAt = left,
                ConnectedSeconds = (int)(left - joined).TotalSeconds
            });

            person.Busy.Add((joined, left));
        }

        context.Meetings.Add(meeting);
        return true;
    }

    private async Task<int> CreateCallsAsync(
        Company company, List<Person> demoPersons, DateOnly from, DateOnly to, Random random, CancellationToken cancellationToken)
    {
        var conversations = new Dictionary<string, Conversation>();
        int count = 0;

        for (DateOnly date = from; date <= to; date = date.AddDays(1))
        {
            List<Person> present = demoPersons.Where(p => p.IsAvailable(date)).ToList();
            if (present.Count < 2)
            {
                continue;
            }

            int calls = 1 + random.Next(3);
            for (int i = 0; i < calls; i++)
            {
                Person caller = present[random.Next(present.Count)];
                List<Person> sameTeam = present.Where(p => p != caller && p.Floor == caller.Floor).ToList();
                List<Person> pool = sameTeam.Count > 0 && random.NextDouble() < 0.7 ? sameTeam : present.Where(p => p != caller).ToList();
                Person callee = pool[random.Next(pool.Count)];

                // Mesai içinde, öğle arası dışında boş bir an (en fazla 6 deneme)
                for (int attempt = 0; attempt < 6; attempt++)
                {
                    int minuteOfDay = 9 * 60 + 45 + random.Next(7 * 60 + 30);
                    if (minuteOfDay is > 11 * 60 + 50 and < 13 * 60 + 10)
                    {
                        continue;
                    }

                    DateTime start = Whole(AppTimeZone.TurkeyTimeToUtc(date, new TimeOnly(minuteOfDay / 60, minuteOfDay % 60)).AddSeconds(random.Next(60)));
                    DateTime end = Whole(start.AddMinutes(3 + random.Next(13)).AddSeconds(random.Next(60)));
                    if (!caller.Fits(date, start, end) || !callee.Fits(date, start, end) || !caller.IsFree(start, end) || !callee.IsFree(start, end))
                    {
                        continue;
                    }

                    Conversation conversation = await GetDirectConversationAsync(company.Id, caller.User.Id, callee.User.Id, conversations, cancellationToken);
                    context.Calls.Add(new Call
                    {
                        CompanyId = company.Id,
                        Conversation = conversation,
                        CallerId = caller.User.Id,
                        CalleeId = callee.User.Id,
                        Status = CallStatus.Ended,
                        Outcome = CallOutcome.Completed,
                        AnsweredAt = start,
                        EndedAt = end,
                        DurationSeconds = (int)(end - start).TotalSeconds
                    });

                    caller.Busy.Add((start, end));
                    callee.Busy.Add((start, end));
                    count++;
                    break;
                }
            }
        }

        return count;
    }

    // Görüşme bir özel sohbete bağlı: varsa onu, yoksa yenisini (iki üyeli) kullanır
    private async Task<Conversation> GetDirectConversationAsync(
        Guid companyId, Guid firstUserId, Guid secondUserId, Dictionary<string, Conversation> cache, CancellationToken cancellationToken)
    {
        string key = DirectKey.For(firstUserId, secondUserId);
        if (cache.TryGetValue(key, out Conversation? cached))
        {
            return cached;
        }

        Conversation? existing = await context.Conversations
            .IgnoreQueryFilters(CompanyFilter)
            .FirstOrDefaultAsync(c => c.CompanyId == companyId && c.DirectKey == key, cancellationToken);

        Conversation conversation = existing ?? new Conversation
        {
            CompanyId = companyId,
            Type = ConversationType.Direct,
            DirectKey = key,
            Members =
            [
                new ConversationMember { CompanyId = companyId, UserId = firstUserId },
                new ConversationMember { CompanyId = companyId, UserId = secondUserId }
            ]
        };

        if (existing is null)
        {
            context.Conversations.Add(conversation);
        }

        cache[key] = conversation;
        return conversation;
    }

    // =====================================================================
    // AKTİFLİK (ham kayıtlar)
    // =====================================================================

    // Bir kişinin bir günü: geliş (Active), öğle arası (çoğu Offline), gün içinde 2-4 kez Away, çıkış (Offline).
    // Toplantı ve görüşmelerde kişi çevrimiçidir; geliş ondan önce, çıkış ondan sonra olur.
    private static List<ActivityEvent> BuildDayEvents(Guid companyId, Person person, DateOnly date, ReportWorkDay day, Random random)
    {
        DateTime start = day.StartUtc;
        DateTime end = day.EndUtc;
        bool isFriday = date.DayOfWeek == DayOfWeek.Friday;

        List<(DateTime Start, DateTime End)> busy = person.Busy
            .Where(b => b.Start < end && b.End > start)
            .OrderBy(b => b.Start)
            .ToList();

        DateTime arrival = start.AddMinutes(Clamp(person.Style.ArrivalMean + Normal(random) * 9, -20, 45));
        double fridayEarly = isFriday ? 20 + random.Next(35) : 0;
        DateTime departure = end.AddMinutes(Clamp(person.Style.DepartureMean + Normal(random) * 12 - fridayEarly, -80, 50));

        if (busy.Count > 0)
        {
            DateTime beforeFirst = busy[0].Start.AddMinutes(-(3 + random.Next(8)));
            DateTime afterLast = busy[^1].End.AddMinutes(3 + random.Next(8));
            arrival = arrival < beforeFirst ? arrival : beforeFirst;
            departure = departure > afterLast ? departure : afterLast;
        }

        if (departure < arrival.AddHours(2))
        {
            departure = arrival.AddHours(2);
        }

        var events = new List<(DateTime At, ActivityState State)> { (arrival, ActivityState.Active) };
        var blocked = new List<(DateTime Start, DateTime End)>(busy);

        // Öğle arası: çoğu kişi çıkar, bir kısmı "uzakta" kalır, birkaçı masasında yer
        if (day.LunchUtc is UtcRange lunch && lunch.Start > arrival.AddMinutes(30) && lunch.End < departure.AddMinutes(-30))
        {
            DateTime lunchOut = lunch.Start.AddMinutes(-3 + random.Next(10));
            DateTime lunchBack = lunch.End.AddMinutes(-6 + random.Next(12));
            double choice = random.NextDouble();

            if (choice < 0.75)
            {
                events.Add((lunchOut, ActivityState.Offline));
                events.Add((lunchBack, ActivityState.Active));
            }
            else if (choice < 0.9)
            {
                events.Add((lunchOut, ActivityState.Away));
                events.Add((lunchBack, ActivityState.Active));
            }

            blocked.Add((lunchOut.AddMinutes(-10), lunchBack.AddMinutes(10)));
        }

        // Gün içindeki "uzakta" araları (cuma öğleden sonra bir tane fazla)
        int breaks = (int)Math.Round((2 + random.Next(3) + (isFriday ? 1 : 0)) * person.Style.AwayFactor);
        double window = (departure - arrival).TotalMinutes - 60;
        for (int i = 0; i < breaks && window > 0; i++)
        {
            for (int attempt = 0; attempt < 6; attempt++)
            {
                DateTime awayStart = arrival.AddMinutes(30 + random.NextDouble() * window);
                DateTime awayEnd = awayStart.AddMinutes(5 + random.Next(18));
                if (blocked.Any(b => awayStart < b.End.AddMinutes(3) && awayEnd > b.Start.AddMinutes(-3)))
                {
                    continue;
                }

                events.Add((awayStart, ActivityState.Away));
                events.Add((awayEnd, ActivityState.Active));
                blocked.Add((awayStart, awayEnd));
                break;
            }
        }

        events.Add((departure, ActivityState.Offline));

        // Tam saniyeye yuvarla, sırala; aynı ana denk gelenleri bir saniye kaydır, art arda aynı durumu at
        var result = new List<ActivityEvent>();
        DateTime previous = DateTime.MinValue;
        ActivityState? previousState = null;
        foreach ((DateTime at, ActivityState state) in events.OrderBy(e => e.At))
        {
            DateTime occurredAt = Whole(at.AddSeconds(random.Next(60)));
            if (occurredAt <= previous)
            {
                occurredAt = previous.AddSeconds(1);
            }

            if (state == previousState)
            {
                continue;
            }

            result.Add(new ActivityEvent { CompanyId = companyId, UserId = person.User.Id, State = state, OccurredAt = occurredAt });
            previous = occurredAt;
            previousState = state;
        }

        return result;
    }

    // =====================================================================
    // GÖREVLER (sadece örnek kişiler)
    // =====================================================================

    // Kişi başına: biri zamanında yapılmış, bazısı geç yapılmış, bazısı gecikmiş, biri yaklaşan
    private int CreateTasks(Company company, List<Person> demoPersons, DateOnly from, DateOnly today, Random random)
    {
        int count = 0;
        foreach (Person person in demoPersons)
        {
            string[] titles = TaskTitles.GetValueOrDefault(person.Floor) ?? TaskTitles[AdminFloor];
            List<string> shuffled = titles.OrderBy(_ => random.Next()).ToList();

            // Zamanında
            DateOnly onTimeDue = from.AddDays(5 + random.Next(DayCount - 8));
            AddTask(shuffled[0], onTimeDue, WorkTaskStatus.Done, CompletedAt(onTimeDue.AddDays(-random.Next(3)), random));

            // Geç (çoğu kişide)
            if (random.NextDouble() < 0.6)
            {
                DateOnly lateDue = from.AddDays(3 + random.Next(DayCount - 10));
                AddTask(shuffled[1], lateDue, WorkTaskStatus.Done, CompletedAt(lateDue.AddDays(1 + random.Next(3)), random));
            }

            // Geciken (bazı kişilerde)
            if (random.NextDouble() < 0.45)
            {
                AddTask(shuffled[2], today.AddDays(-(1 + random.Next(6))), WorkTaskStatus.ToDo, null);
            }

            // Yaklaşan
            AddTask(shuffled[3], today.AddDays(2 + random.Next(9)), WorkTaskStatus.ToDo, null);

            void AddTask(string title, DateOnly due, WorkTaskStatus status, DateTime? completedAt)
            {
                context.WorkTasks.Add(new WorkTask
                {
                    CompanyId = company.Id,
                    AssigneeId = person.User.Id,
                    Kind = WorkTaskKind.Personal,
                    Title = title,
                    DueDate = due,
                    Status = status,
                    CompletedAt = completedAt
                });
                count++;
            }
        }

        return count;

        // Tamamlanma: o gün 10:00-17:59 arası (bugünden sonraya taşmaz)
        DateTime CompletedAt(DateOnly date, Random rnd)
        {
            DateOnly day = date < today ? date : today.AddDays(-1);
            return Whole(AppTimeZone.TurkeyTimeToUtc(day, new TimeOnly(10 + rnd.Next(8), rnd.Next(60))));
        }
    }

    // =====================================================================
    // YARDIMCILAR
    // =====================================================================

    // Tam saniye: gerçek kayıtlardan ayırmanın işareti
    private static DateTime Whole(DateTime value)
    {
        return new DateTime(value.Ticks - value.Ticks % TimeSpan.TicksPerSecond, DateTimeKind.Utc);
    }

    // Standart normal dağılımdan bir sayı (Box-Muller)
    private static double Normal(Random random)
    {
        double u1 = 1.0 - random.NextDouble();
        double u2 = random.NextDouble();
        return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
    }

    private static double Clamp(double value, double min, double max)
    {
        return Math.Max(min, Math.Min(max, value));
    }

    private sealed record DemoPersonInfo(string Login, string FirstName, string LastName, string Title, int Floor, bool ManagesDepartment);

    // Geliş ve çıkış: mesaiye göre ortalama dakika (eksi erken). AwayFactor: "uzakta" aralarının sıklığı.
    private sealed record Style(double ArrivalMean, double DepartureMean, double AwayFactor);

    // Üretim sırasında bir kişi: çalıştığı günler (izin düşülmüş), gelmediği günler, dolu saatleri (toplantı, görüşme)
    private sealed class Person(AppUser user, int floor, bool isDemo, Style style)
    {
        public AppUser User => user;
        public int Floor => floor;
        public bool IsDemo => isDemo;
        public Style Style => style;
        public string? Login { get; init; }

        public Dictionary<DateOnly, ReportWorkDay> Days { get; } = [];
        public HashSet<DateOnly> Absent { get; } = [];
        public List<(DateTime Start, DateTime End)> Busy { get; } = [];

        public bool IsAvailable(DateOnly date)
        {
            return Days.ContainsKey(date) && !Absent.Contains(date);
        }

        // Aralık kişinin o günkü mesaisine (yarım gün izinde çalıştığı yarıya) sığıyor mu?
        public bool Fits(DateOnly date, DateTime start, DateTime end)
        {
            return Days.TryGetValue(date, out ReportWorkDay? day) && start >= day.StartUtc.AddMinutes(20) && end <= day.EndUtc;
        }

        // Başka bir toplantı ya da görüşmeyle (5 dakika payla) çakışmıyor mu?
        public bool IsFree(DateTime start, DateTime end)
        {
            return Busy.All(b => end <= b.Start.AddMinutes(-5) || start >= b.End.AddMinutes(5));
        }
    }
}