using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.AuditLogs.Services;

// Handler'ın verdiği bilgiyi (AuditEntry) tam bir kayda çevirir: işlemi yapan, rolü, şirket, IP, cihaz ve zaman burada dolar.
// Kararlar: proje notları, "İşlem kaydı 1. adım kararları (17 Aralık 2026)".
public class AuditLogWriter(
    ICurrentUserService currentUser,
    IRequestContext requestContext,
    UserManager<AppUser> userManager,
    IAuditLogStore auditLogStore,
    IUnitOfWork unitOfWork) : IAuditLog
{
    public async Task<AuditLog> AddAsync(AuditEntry entry, CancellationToken cancellationToken = default)
    {
        AuditLog log = await BuildAsync(entry);
        auditLogStore.Add(log);
        return log;
    }

    public async Task<AuditLog> AddAndSaveAsync(AuditEntry entry, CancellationToken cancellationToken = default)
    {
        AuditLog log = await AddAsync(entry, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return log;
    }



    private async Task<AuditLog> BuildAsync(AuditEntry entry)
    {
        AuditEventDefinition definition = entry.Event;

        var log = new AuditLog
        {
            CompanyId = entry.CompanyId ?? currentUser.CompanyId,
            OccurredAt = DateTime.UtcNow,
            EventCode = definition.Code,
            Category = definition.Category,
            Severity = PickSeverity(definition.Severity, entry.Severity),
            TargetType = entry.TargetType,
            TargetId = entry.TargetId,
            TargetName = entry.TargetName,
            TargetDetail = entry.TargetDetail,
            Summary = string.IsNullOrEmpty(entry.Summary) ? null : entry.Summary,
            Changes = entry.Changes.ToList(),
            Details = entry.Details.ToList(),
            IpAddress = requestContext.IpAddress,
            Device = requestContext.Device
        };

        await FillActorAsync(log, entry);
        return log;
    }

    // İşlemi yapan, işlem ANINDAKİ haliyle.
    private async Task FillActorAsync(AuditLog log, AuditEntry entry)
    {
        AuditActorKind kind = entry.ActorKind ?? PickDefaultActorKind(entry);
        log.ActorKind = kind;
        if (kind == AuditActorKind.System && entry.PlatformActor)
        {
            // Şirketin işlem kaydında uygulama sahibinin kendisi değil "Atria" görünür; isteğin IP'si ve cihazı da onundur, yazılmaz
            log.ActorName = AuditActorNames.Platform;
            log.IpAddress = null;
            log.Device = null;
            return;
        }

        if (kind == AuditActorKind.System)
        {
            log.ActorName = AuditActorNames.System;
            return;
        }

        if (kind == AuditActorKind.Anonymous)
        {
            log.ActorName = AuditActorNames.Anonymous;
            return;
        }

        // Kişi açıkça verildiyse (başarılı giriş, ilk şifre) ad ve rol veritabanından okunur: token'da henüz yok
        // ya da ilk giriş token'ı olduğu için güvenilecek rol bilgisi taşımayabilir.
        if (entry.ActorUserId.HasValue)
        {
            await FillGivenUserAsync(log, entry.ActorUserId.Value);
            return;
        }

        // Kişi: rol, isteği yetkilendiren token'daki rol (işleme izin veren o). Atria'da herkesin tek rolü var.
        // Ad veritabanından: FindByIdAsync önce bu istekte zaten yüklenmiş kullanıcıya bakar, çoğu zaman sorgu atmaz.
        Guid? userId = currentUser.UserId;
        log.ActorUserId = userId;
        log.ActorRole = RoleNames.All.FirstOrDefault(currentUser.IsInRole);

        AppUser? user = null;
        if (userId.HasValue)
        {
            user = await userManager.FindByIdAsync(userId.Value.ToString());
        }

        log.ActorName = user?.FullName ?? AuditActorNames.Unknown;
    }

    // Tür verilmediyse: kişi verilmiş ya da giriş yapılmışsa Kişi, değilse Sistem.
    private AuditActorKind PickDefaultActorKind(AuditEntry entry)
    {
        if (entry.ActorUserId.HasValue || currentUser.IsAuthenticated)
        {
            return AuditActorKind.User;
        }

        return AuditActorKind.System;
    }

    private async Task FillGivenUserAsync(AuditLog log, Guid userId)
    {
        log.ActorUserId = userId;

        AppUser? user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            log.ActorName = AuditActorNames.Unknown;
            return;
        }

        log.ActorName = user.FullName;

        IList<string> roles = await userManager.GetRolesAsync(user);
        log.ActorRole = RoleNames.All.FirstOrDefault(roles.Contains);
    }

    // Kayıt katalogdaki önemi sadece YÜKSELTEBİLİR, düşüremez.
    private static AuditSeverity PickSeverity(AuditSeverity catalogSeverity, AuditSeverity? requested)
    {
        if (requested.HasValue && requested.Value > catalogSeverity)
        {
            return requested.Value;
        }

        return catalogSeverity;
    }
}