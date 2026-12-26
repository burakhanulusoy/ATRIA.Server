using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Entities.Common;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace ATRIA.Persistence.Context;

// =====================================================================================
// AppDbContext: Veritabanının C#'taki karşılığı.
// IdentityDbContext'ten türediği için Users, Roles, UserRoles gibi Identity tabloları otomatik gelir.
// <AppUser, AppRole, Guid> = bizim kullanıcı sınıfımız, rol sınıfımız ve Id'lerin tipi.
//
// Primary constructor: DI bu sınıfı oluştururken iki şey verir:
//   options     → bağlantı cümlesi, PostgreSQL ayarı, interceptor (Persistence ServiceRegistration'da kurduk)
//   currentUser → giriş yapan kullanıcının bilgisi (Infrastructure'da kaydettik)
// ": IdentityDbContext<...>(options)" → options'ı üst sınıfa iletir; EF ayarlarını oradan okur.
// =====================================================================================
public class AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUserService currentUser)
      : IdentityDbContext<AppUser, AppRole, Guid>(options), IDataProtectionKeyContext
{
    // ---------- TABLOLAR ----------
    // _context.Companies, _context.Departments diye kullanırız.
    // Set<Company>() EF'in o tabloyu temsil eden nesnesini verir; EF bunu saklar, her seferinde aynısını döndürür.
    public DbSet<Company> Companies
    {
        get { return Set<Company>(); }
    }

    public DbSet<Department> Departments
    {
        get { return Set<Department>(); }
    }

    public DbSet<RefreshToken> RefreshTokens
    {
        get { return Set<RefreshToken>(); }
    }

    public DbSet<EmployeeProfile> EmployeeProfiles
    {
        get { return Set<EmployeeProfile>(); }
    }

    public DbSet<EmployeeDocument> EmployeeDocuments
    {
        get { return Set<EmployeeDocument>(); }
    }

    public DbSet<DeskGroup> DeskGroups
    {

        get { return Set<DeskGroup>(); }

    }

    public DbSet<AuditLog> AuditLogs { get { return Set<AuditLog>(); } }   // İşlem kaydı
    public DbSet<VerificationCode> VerificationCodes { get { return Set<VerificationCode>(); } }   // Doğrulama kodları (Profilim P3)

    public DbSet<SecurityToken> SecurityTokens { get { return Set<SecurityToken>(); } }            // Tek kullanımlık güvenlik biletleri (Profilim P4)

    public DbSet<TrustedDevice> TrustedDevices { get { return Set<TrustedDevice>(); } }            // Güvenilen cihazlar (iki adımlı giriş)
    public DbSet<BackupCode> BackupCodes { get { return Set<BackupCode>(); } }                     // Uygulama sahibinin yedek kodları
    public DbSet<SupportTicket> SupportTickets { get { return Set<SupportTicket>(); } }               // Destek talepleri (D1)
    public DbSet<SupportMessage> SupportMessages { get { return Set<SupportMessage>(); } }
    public DbSet<SupportAttachment> SupportAttachments { get { return Set<SupportAttachment>(); } }

    public DbSet<ServiceHealthSample> ServiceHealthSamples { get { return Set<ServiceHealthSample>(); } }   // Sistem durumu: 5 dakikalık sonuçlar (Y1)
    public DbSet<ServiceIncident> ServiceIncidents { get { return Set<ServiceIncident>(); } }               // Sistem durumu: kesintiler (Y1)



    public DbSet<AiApiKey> AiApiKeys { get { return Set<AiApiKey>(); } }                          // Yapay zekâ anahtarları (şifreli)
    public DbSet<AiModelSetting> AiModelSettings { get { return Set<AiModelSetting>(); } }        // Her işin modeli, değişiklik başına bir satır
    public DbSet<AiUsageRecord> AiUsageRecords { get { return Set<AiUsageRecord>(); } }           // İstek başına masraf, değişmez

    public DbSet<AiLimitSettings> AiLimitSettings { get { return Set<AiLimitSettings>(); } }      // Paket sınırları (tek satır)
    public DbSet<CompanyAiSetting> CompanyAiSettings { get { return Set<CompanyAiSetting>(); } }  // Şirketin yapay zekâ ayarı
    public DbSet<AiConsent> AiConsents { get { return Set<AiConsent>(); } }                       // Müdürün kararları
    public DbSet<AiExtraAllowance> AiExtraAllowances { get { return Set<AiExtraAllowance>(); } }  // Aylık ek haklar
    public DbSet<AiLimitAlert> AiLimitAlerts { get { return Set<AiLimitAlert>(); } }              // Gönderilmiş harcama uyarıları

    public DbSet<AssistantMessage> AssistantMessages { get { return Set<AssistantMessage>(); } }  // Atria Asistan sohbetleri (şifreli)

    public DbSet<AssistantDailyUsage> AssistantDailyUsages { get { return Set<AssistantDailyUsage>(); } }          // Kişi başı günlük soru sayısı
    public DbSet<AssistantAnswerRating> AssistantAnswerRatings { get { return Set<AssistantAnswerRating>(); } }    // Cevaplara verilen 👍 ve 👎


    public DbSet<MeetingNotePart> MeetingNoteParts { get { return Set<MeetingNotePart>(); } }            // Konuşma parçaları (şifreli, en fazla 24 saat)

    public DbSet<MeetingSummary> MeetingSummaries { get { return Set<MeetingSummary>(); } }   // Toplantı özetleri (şifreli)
    public DbSet<MeetingMemory> MeetingMemories { get { return Set<MeetingMemory>(); } }      // Özetlerin aranabilir hâli (şifreli)

    public DbSet<MeetingNoteSession> MeetingNoteSessions { get { return Set<MeetingNoteSession>(); } }   // Toplantıda not alma
    public DbSet<MeetingNoteConsent> MeetingNoteConsents { get { return Set<MeetingNoteConsent>(); } }   // Kişilerin kendi sesi için cevapları

    public DbSet<ActivityEvent> ActivityEvents { get { return Set<ActivityEvent>(); } }
    public DbSet<ActivityDailySummary> ActivityDailySummaries { get { return Set<ActivityDailySummary>(); } }

    public DbSet<Call> Calls { get { return Set<Call>(); } }
    public DbSet<WorkTaskHistory> WorkTaskHistories { get { return Set<WorkTaskHistory>(); } }
    public DbSet<Meeting> Meetings { get { return Set<Meeting>(); } }
    public DbSet<MeetingParticipant> MeetingParticipants { get { return Set<MeetingParticipant>(); } }
    public DbSet<MeetingMessage> MeetingMessages { get { return Set<MeetingMessage>(); } }
    public DbSet<WorkTask> WorkTasks { get { return Set<WorkTask>(); } }
    public DbSet<LeaveEntitlementChange> LeaveEntitlementChanges { get { return Set<LeaveEntitlementChange>(); } }
    public DbSet<LeaveRequest> LeaveRequests { get { return Set<LeaveRequest>(); } }
    public DbSet<LeaveRequestHistory> LeaveRequestHistories { get { return Set<LeaveRequestHistory>(); } }
    public DbSet<CompanyHoliday> CompanyHolidays { get { return Set<CompanyHoliday>(); } }
    public DbSet<LeaveBalanceAdjustment> LeaveBalanceAdjustments { get { return Set<LeaveBalanceAdjustment>(); } }
    public DbSet<Conversation> Conversations { get { return Set<Conversation>(); } }
    public DbSet<ConversationMember> ConversationMembers { get { return Set<ConversationMember>(); } }
    public DbSet<Message> Messages { get { return Set<Message>(); } }
    public DbSet<MessageAttachment> MessageAttachments { get { return Set<MessageAttachment>(); } }
    public DbSet<MessageReaction> MessageReactions { get { return Set<MessageReaction>(); } }

    public DbSet<MessageRetentionPolicy> MessageRetentionPolicies { get { return Set<MessageRetentionPolicy>(); } }   // Mesajların saklanma süresi
    public DbSet<Notification> Notifications { get { return Set<Notification>(); } }   // Zildeki bildirimler


    // ASP.NET'in ortak anahtarı (şifreli). Tabloyu ASP.NET kendisi okur ve yazar; bizim kodumuz dokunmaz.
    public DbSet<DataProtectionKey> DataProtectionKeys { get { return Set<DataProtectionKey>(); } }


    // ---------- GİRİŞ YAPANIN ŞİRKETİ ----------
    // Şirket filtresi bu değeri kullanır. Ahmet ABC'den giriş yaptıysa ABC'nin Id'si, Oğuz Nova'dan girdiyse Nova'nınki.
    // Giriş yapılmadıysa ya da uygulama sahibiyse null.
    private Guid? CurrentCompanyId
    {
        get { return currentUser.CompanyId; }
    }

    // ---------- MODELİN KURULMASI ----------
    // EF, uygulama açıldıktan sonra veritabanını ilk kez kullanacağı an bu metodu BİR KERE çalıştırır.
    // Burada "hangi tablo var, hangi sütun ne uzunlukta, hangi filtre var" bilgilerini EF'e anlatıyoruz.
    // EF sonucu saklar, bir daha çalıştırmaz.
    protected override void OnModelCreating(ModelBuilder builder)
    {
        // 1) Önce Identity kendi tablolarını kursun. Bunu en başta çağırmazsak Identity tabloları eksik kalır.
        base.OnModelCreating(builder);

        // 2) Configurations klasöründeki bütün ayar dosyalarını (CompanyConfiguration, DepartmentConfiguration...)
        //    bulup uygular. Yeni bir Configuration dosyası eklediğinde buraya dokunmana gerek yok.
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // 3) Identity'nin yardımcı tablolarına "AspNet..." öneki yerine sade isimler veriyoruz.
        builder.Entity<IdentityUserRole<Guid>>().ToTable("UserRoles");
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogins");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("UserTokens");
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("RoleClaims");

        // 4) Global filtreleri ekle (soft delete + şirket).
        ApplyGlobalFilters(builder);

        // 5) İşlem kaydının şirket filtresi. Tablo CompanyEntity değil (CompanyId boş olabilir), filtreyi elle veriyoruz.
        ApplyAuditLogFilter(builder);


        // 6) Destek taleplerinin şirket filtresi (CompanyId boş olabilir, işlem kaydındaki gibi elle)
        ApplySupportFilters(builder);
    }

    // ---------- FİLTRELERİ DAĞITAN METOT ----------
    // Modeldeki bütün tabloları tek tek dolaşır ve her birine uygun filtreyi ekler:
    //   BaseEntity'den türüyorsa     → soft delete filtresi
    //   CompanyEntity'den türüyorsa  → şirket filtresi de
    private void ApplyGlobalFilters(ModelBuilder builder)
    {
        // Modeldeki bütün tablolar. ToList(): döngüde modele filtre ekliyoruz, kopyası üzerinde dönmek güvenli.
        var entityTypes = builder.Model.GetEntityTypes().ToList();

        foreach (var entityType in entityTypes)
        {
            // Tablonun C# sınıfı: typeof(Company), typeof(Department), typeof(AppUser)...
            Type clrType = entityType.ClrType;

            // Bu sınıf BaseEntity'den türüyor mu? Evet → soft delete filtresi ekle.
            if (typeof(BaseEntity).IsAssignableFrom(clrType))
            {
                InvokeGenericFilter(nameof(ApplySoftDeleteFilter), clrType, builder);
            }

            // Bu sınıf CompanyEntity'den türüyor mu? Evet → şirket filtresi de ekle.
            if (typeof(CompanyEntity).IsAssignableFrom(clrType))
            {
                InvokeGenericFilter(nameof(ApplyCompanyFilter), clrType, builder);
            }
        }
    }

    // ---------- GENERIC METODU ÇAĞIRAN YARDIMCI ----------
    // Örnek: InvokeGenericFilter("ApplyCompanyFilter", typeof(Department), builder)
    //        → sonuçta ApplyCompanyFilter<Department>(builder) çağrılmış olur.
    private void InvokeGenericFilter(string methodName, Type entityType, ModelBuilder builder)
    {
        // 1) Metodu adıyla bul. NonPublic = private, Instance = static değil (bu nesneye ait).
        MethodInfo? method = typeof(AppDbContext).GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Instance);

        if (method == null)
        {
            // Sadece metot adını yanlış yazarsak buraya düşeriz; uygulama açılırken hemen fark ederiz.
            throw new InvalidOperationException($"{methodName} metodu bulunamadı.");
        }

        // 2) Generic metoda gerçek tipi ver: ApplyCompanyFilter<TEntity> → ApplyCompanyFilter<Department>
        MethodInfo genericMethod = method.MakeGenericMethod(entityType);

        // 3) Çağır. "this" = bu AppDbContext üzerinden; parametre olarak builder'ı ver.
        genericMethod.Invoke(this, new object[] { builder });
    }

    // ---------- FİLTRE 1: SOFT DELETE ----------
    // Bu tablodan okurken silinmişleri getirme: WHERE "IsDeleted" = false
    // "where TEntity : BaseEntity" → derleyici TEntity'de IsDeleted alanı olduğunu bilir.
    private void ApplySoftDeleteFilter<TEntity>(ModelBuilder builder) where TEntity : BaseEntity
    {
        builder.Entity<TEntity>().HasQueryFilter(QueryFilterNames.SoftDelete, e => !e.IsDeleted);
    }

    // ---------- FİLTRE 2: ŞİRKET ----------
    // Bu tablodan okurken sadece giriş yapanın şirketini getir: WHERE "CompanyId" = (giriş yapanın şirketi)
    // CurrentCompanyId null ise eşitlik hiçbir kayıtta sağlanmaz ve HİÇBİR ŞEY dönmez.
    // Bilerek böyle: şüphede kalırsan gösterme (güvenli varsayılan).
    private void ApplyCompanyFilter<TEntity>(ModelBuilder builder) where TEntity : CompanyEntity
    {
        builder.Entity<TEntity>().HasQueryFilter(QueryFilterNames.Company, e => e.CompanyId == CurrentCompanyId);
    }


    // ---------- FİLTRE 3: İŞLEM KAYDININ ŞİRKETİ ----------
    // Sadece giriş yapanın şirketinin kayıtları. "CompanyId != null" bilerek yazıldı: EF, C#'taki gibi "null == null"u
    // eşit sayar; o zaman şirketsiz kayıtlar (yanlış şirket koduyla giriş denemesi) şirketi olmayan bir istekte görünebilirdi.
    // Şirketsiz kayıtlar böylece hiçbir sorguya düşmez; uygulama sahibinin paneli IgnoreQueryFilters ile okur.
    private void ApplyAuditLogFilter(ModelBuilder builder)
    {
        builder.Entity<AuditLog>().HasQueryFilter(QueryFilterNames.Company, a => a.CompanyId != null && a.CompanyId == CurrentCompanyId);
    }


    // ---------- FİLTRE 4: DESTEK TALEPLERİNİN ŞİRKETİ ----------
    // Mesajlar ve dosyalar da talebin şirketine bağlı: birinin Id'si bilinse bile başka şirket okuyamaz.
    // Uygulama sahibinin sorguları IgnoreQueryFilters ile okur (SupportTicketStore).
    // OpenedById boşsa giriş yapamayan biri yazmıştır (D2): şirket kodunu bilen herkes yazabildiği için müdüre GÖSTERİLMEZ.
    private void ApplySupportFilters(ModelBuilder builder)
    {
        builder.Entity<SupportTicket>().HasQueryFilter(QueryFilterNames.Company, t => t.OpenedById != null && t.CompanyId != null && t.CompanyId == CurrentCompanyId);
        builder.Entity<SupportMessage>().HasQueryFilter(QueryFilterNames.Company, m => m.Ticket.OpenedById != null && m.Ticket.CompanyId != null && m.Ticket.CompanyId == CurrentCompanyId);
        builder.Entity<SupportAttachment>().HasQueryFilter(QueryFilterNames.Company, a => a.Message.Ticket.OpenedById != null && a.Message.Ticket.CompanyId != null && a.Message.Ticket.CompanyId == CurrentCompanyId);
    }
}