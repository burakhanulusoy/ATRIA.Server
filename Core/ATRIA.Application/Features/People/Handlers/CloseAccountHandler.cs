using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Extensions;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Auth.Services;
using ATRIA.Application.Features.Leaves.Services;
using ATRIA.Application.Features.People.Commands;
using ATRIA.Application.Features.People.Results;
using ATRIA.Application.Features.People.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.People.Handlers;

public class CloseAccountHandler(
    UserManager<AppUser> userManager,
    IAuditLog auditLog,
    IRepository<Department> departmentRepository,
    SessionTerminator sessionTerminator,
    IRepository<RefreshToken> refreshTokenRepository,
    DepartingEmployeeLeaves departingLeaves,
    LeaveNotificationService leaveNotifications,
    PersonNotifier personNotifier,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser) : IRequestHandler<CloseAccountCommand, BaseResult<CloseAccountResult>>
{
    public async Task<BaseResult<CloseAccountResult>> Handle(CloseAccountCommand request, CancellationToken cancellationToken)
    {
        AppUser? user = await userManager.FindByIdAsync(request.UserId.ToString());
        if (user is null || user.CompanyId != currentUser.CompanyId)
        {
            return BaseResult<CloseAccountResult>.NotFound("Kişi bulunamadı.");
        }

        // ---------- KURALLAR ----------
        if (user.Id == currentUser.UserId)
        {
            return BaseResult<CloseAccountResult>.Conflict("Kendi hesabınızı kapatamazsınız.");
        }

        if (user.Status == AccountStatus.Draft)
        {
            return BaseResult<CloseAccountResult>.Conflict("Taslaklar kapatılmaz; henüz açılmış bir hesap yok.");
        }

        if (user.Status == AccountStatus.Closed)
        {
            return BaseResult<CloseAccountResult>.Conflict("Bu hesap zaten kapalı.");
        }

        IList<string> roles = await userManager.GetRolesAsync(user);

        // Şirketin tek müdürü var; hesabı kapanırsa şirketi yönetecek kimse kalmaz
        if (roles.Contains(RoleNames.Manager))
        {
            return BaseResult<CloseAccountResult>.Conflict("Müdür hesabı kapatılamaz.");
        }

        // İK rolünü sadece müdür verdiği gibi, İK hesabını da sadece müdür kapatır
        if (roles.Contains(RoleNames.HumanResources) && !currentUser.IsInRole(RoleNames.Manager))
        {
            return BaseResult<CloseAccountResult>.Forbidden("İnsan Kaynakları hesabını sadece müdür kapatabilir.");
        }

        // ---------- DEĞİŞİKLİKLER ----------
        // Yöneticiyse departman yöneticisiz kalır (rolüne dokunmuyoruz: kapalı hesabın rolü geçmiş kaydı olarak kalır)
        Department? department = null;
        bool wasManager = false;
        if (user.DepartmentId is not null)
        {
            department = await departmentRepository.GetByIdAsync(user.DepartmentId.Value);
            wasManager = department is not null && department.ManagerId == user.Id;

            if (wasManager)
            {
                department!.ManagerId = null;
            }
        }

        // Açık oturumları sonlandır: iptal edilmemiş bütün refresh token'lar iptal edilir.
        // GetWhereAsync takip etmeyen (no-tracking) liste döner; değişikliği Update ile bildiriyoruz.
        DateTime now = DateTime.UtcNow;
        var activeTokens = await refreshTokenRepository.GetWhereAsync(t => t.UserId == user.Id && t.RevokedAt == null);
        foreach (RefreshToken token in activeTokens)
        {
            token.RevokedAt = now;
            refreshTokenRepository.Update(token);
        }

        // Kapalı: giriş yapamaz (Login 403), koltuk saymaz (kapasite ve şirket sınırı boşalır)
        user.Status = AccountStatus.Closed;
        // Masası boşalır (yeni katta / kapalı hesapta eski masa geçersiz)
        user.DeskGroupId = null;
        user.DeskIndex = null;

        // Bekleyen talepleri ve başlamamış izinleri iptal olur
        IReadOnlyList<LeaveRequest> cancelledLeaves = await departingLeaves.CancelAsync(user.Id, currentUser.UserId!.Value);

        await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // İşlem kaydı: kapatmayla aynı işlemde yazılır. İK hesabı kapatıldıysa Kritik.
            await auditLog.AddAsync(new AuditEntry
            {
                Event = AuditEvents.AccountClosed,
                TargetType = AuditTargetType.Person,
                TargetId = user.Id,
                TargetName = user.FullName,
                TargetDetail = department?.Name,
                Details = BuildAuditDetails(activeTokens.Count, cancelledLeaves.Count, wasManager ? department!.Name : null),
                Severity = roles.Contains(RoleNames.HumanResources) ? AuditSeverity.Critical : null
            }, cancellationToken);

            // Kullanıcı + departman + token + izin değişiklikleri aynı SaveChanges'te.
            // UpdateAsync değil: o, aynı anda onaylanan izindeki çakışmayı yutar, kullanıcı 409 yerine 500 görürdü.
            await unitOfWork.SaveChangesAsync(cancellationToken);

            // Güvenlik damgası: kişiye bağlı Identity işaretlerini (şifre sıfırlama bağlantısı gibi) geçersiz kılar
            (await userManager.UpdateSecurityStampAsync(user)).EnsureSucceeded();
        }, cancellationToken);

        // Açık erişim token'ları bir sonraki istekte düşer (damga kontrolü), açık sekmeler haberdar olur (Profilim P5)
        await sessionTerminator.AfterStampChangedAsync(user.Id);

        await leaveNotifications.NotifyAccountClosedAsync(user, cancelledLeaves);

        await personNotifier.AccountClosedAsync(user, department);

        return BaseResult<CloseAccountResult>.Success(
            new CloseAccountResult(wasManager, wasManager ? department!.Name : null, cancelledLeaves.Count));
    }

    // Kayıttaki ayrıntılar: kaç oturum kapandı, kaç izin iptal oldu, yöneticiyse hangi departman yöneticisiz kaldı
    private static List<AuditLogDetail> BuildAuditDetails(int closedSessions, int cancelledLeaves, string? departmentLeftWithoutManager)
    {
        var details = new List<AuditLogDetail>
        {
            new() { Label = "Kapatılan oturum", Value = closedSessions.ToString() }
        };

        if (cancelledLeaves > 0)
        {
            details.Add(new AuditLogDetail { Label = "İptal edilen izin", Value = cancelledLeaves.ToString() });
        }

        if (departmentLeftWithoutManager is not null)
        {
            details.Add(new AuditLogDetail { Label = "Yöneticisiz kalan departman", Value = departmentLeftWithoutManager });
        }

        return details;
    }
}