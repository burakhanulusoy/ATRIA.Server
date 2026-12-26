using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Contracts.Realtime;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using System.Globalization;

namespace ATRIA.Application.Features.Companies.Services;



// Damga önbelleğinin (1 dk) dolması beklenmesin;
// Askıya alma ve askıdan çıkarmanın TEK yeri: uygulama sahibinin düğmeleri, abonelik güncellemesi ve gece işi kullanır.
// Kararlar: proje notları, "Uygulama sahibi O2 kararları (19 Aralık 2026)".
public class CompanySuspensionService(
    IRepository<Company> companyRepository,
    ICompanyAdminStore companyAdminStore,
    IAuditLog auditLog,
    IUnitOfWork unitOfWork,
    IEmailQueue emailQueue,
    ISessionStampValidator stampValidator,
    ISessionNotifier sessionNotifier)
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    // Şirketi askıya alır ve KAYDEDER: durum + işlem kaydı + bütün oturumların kapanması tek işlemde.
    // Sonra (işlem bittikten sonra) damga önbelleği temizlenir, açık ekranlara sinyal gider, müdürlere e-posta kuyruğa girer.
    // byPlatform: uygulama sahibi yaptıysa true (kayıtta "Atria"); gece işiyse false (kayıtta "Atria (otomatik)").
    public async Task SuspendAsync(Company company, CompanySuspensionReason reason, string? note, bool byPlatform, CancellationToken cancellationToken)
    {
        DateTime nowUtc = DateTime.UtcNow;

        company.Status = CompanyStatus.Suspended;
        company.SuspensionReason = reason;
        company.SuspensionNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        company.SuspendedAt = nowUtc;
        companyRepository.Update(company);

        IReadOnlyList<UserContactRow> managers = await companyAdminStore.GetManagerContactsAsync(company.Id, cancellationToken);
        IReadOnlyList<Guid> userIds = [];

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await auditLog.AddAsync(new AuditEntry
            {
                Event = AuditEvents.CompanySuspended,
                TargetType = AuditTargetType.Company,
                TargetId = company.Id,
                TargetName = company.Name,
                TargetDetail = company.Code,
                Summary = DisplayNames.ForSuspensionReason(reason),
                // Uygulama sahibinin notu buraya yazılmaz: bu kayıt şirketin işlem kaydında, müdür okur
                Details = [new AuditLogDetail { Label = "Neden", Value = DisplayNames.ForSuspensionReason(reason) }],
                CompanyId = company.Id,
                ActorKind = AuditActorKind.System,
                PlatformActor = byPlatform
            }, cancellationToken);

            await unitOfWork.SaveChangesAsync(cancellationToken);

            // Aynı işlemin içinde: refresh token'lar iptal, damgalar yenilenir
            userIds = await companyAdminStore.EndAllSessionsAsync(company.Id, nowUtc, cancellationToken);
        }, cancellationToken);

        // Bu sunucudaki damga önbelleği (1 dk) beklenmesin; açık ekranlar "oturumun sona erdi"ye düşsün
        foreach (Guid userId in userIds)
        {
            await stampValidator.ForgetAsync(userId);
            await sessionNotifier.SessionsChangedAsync(userId);
        }

        string reasonText = DisplayNames.ForSuspensionReason(reason);
        string suspendedAtText = AppTimeZone.ToTurkeyTime(nowUtc).ToString("d MMMM yyyy, HH:mm", Turkish);
        foreach (UserContactRow manager in managers)
        {
            var email = new CompanySuspendedEmail(manager.Email, manager.FullName, company.Name, reasonText, suspendedAtText);
            emailQueue.Enqueue(service => service.SendCompanySuspendedAsync(email, CancellationToken.None));
        }
    }

    // Askıdan çıkarır ama KAYDETMEZ: çağıran kendi değişiklikleriyle birlikte kaydeder (abonelik güncellemesi tek kayıt olsun).
    // Müdür hiç ilk girişini tamamlamadıysa şirket Kurulumda'ya döner, yoksa Aktif olur.
    public async Task PrepareReactivationAsync(Company company, string reasonDetail, CancellationToken cancellationToken)
    {
        CompanySuspensionReason? previousReason = company.SuspensionReason;

        bool hasActiveUser = await companyAdminStore.HasActiveUserAsync(company.Id, cancellationToken);
        company.Status = hasActiveUser ? CompanyStatus.Active : CompanyStatus.Setup;
        company.SuspensionReason = null;
        company.SuspensionNote = null;
        company.SuspendedAt = null;
        companyRepository.Update(company);

        var details = new List<AuditLogDetail>
        {
            new() { Label = "Askıya alma nedeni", Value = previousReason is null ? "-" : DisplayNames.ForSuspensionReason(previousReason.Value) },
            new() { Label = "Nasıl açıldı", Value = reasonDetail },
            new() { Label = "Yeni durum", Value = hasActiveUser ? "Aktif" : "Kurulumda (müdür ilk girişini bekliyor)" }
        };

        await auditLog.AddAsync(new AuditEntry
        {
            Event = AuditEvents.CompanyReactivated,
            TargetType = AuditTargetType.Company,
            TargetId = company.Id,
            TargetName = company.Name,
            TargetDetail = company.Code,
            Details = details,
            CompanyId = company.Id,
            ActorKind = AuditActorKind.System,
            PlatformActor = true
        }, cancellationToken);
    }
}