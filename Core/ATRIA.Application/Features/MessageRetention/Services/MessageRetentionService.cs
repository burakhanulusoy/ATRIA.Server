using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.MessageRetention.Results;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.MessageRetention.Services;

// Saklama ayarının ortak işleri: yükleme, kaydetme (işlem kaydıyla birlikte), sayım ve ekrandaki durum.
public class MessageRetentionService(
    IRepository<MessageRetentionPolicy> policyRepository,
    IRepository<Company> companyRepository,
    IMessageRetentionStore store,
    UserManager<AppUser> userManager,
    IAuditLog auditLog,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser)
{
    // Müdür hiç dokunmadıysa varsayılan ayar (henüz kaydedilmemiş) döner
    public async Task<MessageRetentionPolicy> LoadAsync(Guid companyId)
    {
        MessageRetentionPolicy policy = await policyRepository.GetFirstAsync(p => p.CompanyId == companyId)
            ?? new MessageRetentionPolicy { CompanyId = companyId };

        policy.Settle(AppTimeZone.TodayInTurkey());
        return policy;
    }

    // startsOn: değişiklik 30 gün bekleyecekse başlayacağı gün (işlem kaydına yazılır)
    public async Task SaveAsync(
        MessageRetentionPolicy policy, AuditEventDefinition auditEvent, AuditChangeList changes, DateOnly? startsOn, CancellationToken cancellationToken)
    {
        AppUser? manager = await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString());
        policy.ChangedByName = manager?.FullName;
        policy.ChangedAt = DateTime.UtcNow;

        // Satır ilk değişiklikte açılır
        if (!await policyRepository.AnyAsync(p => p.CompanyId == policy.CompanyId))
        {
            policyRepository.Add(policy);
        }

        Company? company = await companyRepository.GetByIdAsync(policy.CompanyId);
        await auditLog.AddAsync(new AuditEntry
        {
            Event = auditEvent,
            TargetType = AuditTargetType.Company,
            TargetId = policy.CompanyId,
            TargetName = "Mesajların saklanması",
            TargetDetail = company?.Name,
            Summary = changes.BuildSummary(),
            Changes = changes.Items,
            Details = startsOn is null
                ? []
                : [new AuditLogDetail { Label = "Başlayacağı gün", Value = AuditValueFormat.Date(startsOn)! }]
        }, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    // O gün, bu süreyle silinecek mesaj ve dosya sayısı
    public async Task<MessageRetentionCounts> CountAsync(Guid companyId, DateOnly day, int years, CancellationToken cancellationToken)
    {
        return await store.CountAsync(companyId, AppTimeZone.TurkeyDayStartUtc(day.AddYears(-years)), cancellationToken);
    }

    public async Task<MessageRetentionResult> BuildResultAsync(MessageRetentionPolicy policy, CancellationToken cancellationToken)
    {
        MessageRetentionState state = GetState(policy);
        DateOnly? startsOn = state switch
        {
            MessageRetentionState.ShorteningSoon => policy.PendingFrom,
            MessageRetentionState.ResumingSoon => policy.ResumesOn,
            MessageRetentionState.Paused => WaitEnd(),
            _ => null
        };

        var counts = new MessageRetentionCounts(0, 0);
        if (startsOn is DateOnly day)
        {
            counts = await CountAsync(policy.CompanyId, day, policy.PendingYears ?? policy.Years, cancellationToken);
        }

        return new MessageRetentionResult
        {
            State = state,
            Years = policy.Years,
            MinYears = MessageRetentionLimits.MinYears,
            MaxYears = MessageRetentionLimits.MaxYears,
            PendingYears = policy.PendingYears,
            StartsOn = startsOn,
            MessageCount = counts.Messages,
            FileCount = counts.Files,
            ChangedByName = policy.ChangedByName,
            ChangedAt = policy.ChangedAt,
            CanEdit = currentUser.IsInRole(RoleNames.Manager)
        };
    }

    // Bugün başlayan 30 günlük beklemenin bittiği gün
    public static DateOnly WaitEnd()
    {
        return AppTimeZone.TodayInTurkey().AddDays(MessageRetentionLimits.WaitDays);
    }

    private static MessageRetentionState GetState(MessageRetentionPolicy policy)
    {
        if (policy.PausedAt is not null)
        {
            return MessageRetentionState.Paused;
        }

        if (policy.ResumesOn is not null)
        {
            return MessageRetentionState.ResumingSoon;
        }

        return policy.PendingYears is null ? MessageRetentionState.Active : MessageRetentionState.ShorteningSoon;
    }
}