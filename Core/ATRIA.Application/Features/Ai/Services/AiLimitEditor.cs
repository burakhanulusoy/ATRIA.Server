using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Ai.Services;

// Sınır ayarlarını değiştiren handler'ların ortak parçası. KAYDETMEZ, çağıran kaydeder.
public class AiLimitEditor(
    IRepository<AiLimitSettings> limitRepository,
    IRepository<CompanyAiSetting> settingRepository,
    IRepository<Company> companyRepository,
    IAuditLog auditLog)
{
    // Tek satır: yoksa varsayılanlarla oluşturulur
    public async Task<AiLimitSettings> GetForEditAsync()
    {
        AiLimitSettings? limits = await limitRepository.GetFirstAsync(_ => true);
        if (limits is null)
        {
            limits = new AiLimitSettings();
            limitRepository.Add(limits);
        }

        return limits;
    }

    // Uygulama sahibine tek kayıt, yapay zekâsı açık ve durdurulmamış her şirketin kendi kaydına da birer satır
    public async Task WriteAllCompaniesAuditAsync(string summary, CancellationToken cancellationToken)
    {
        await auditLog.AddAsync(new AuditEntry
        {
            Event = AuditEvents.AiStateChanged,
            TargetType = AuditTargetType.AiSettings,
            TargetName = "Bütün şirketler",
            Summary = summary
        }, cancellationToken);

        List<CompanyAiSetting> settings = await settingRepository.GetWhereAsync(s => s.EnabledAt != null && s.PausedAt == null);
        List<Guid> companyIds = settings.Select(s => s.CompanyId).ToList();

        foreach (Company company in await companyRepository.GetWhereAsync(c => companyIds.Contains(c.Id)))
        {
            await auditLog.AddAsync(CompanyAiAdmin.CreateEntry(company, AuditEvents.AiStateChanged, summary), cancellationToken);
        }
    }
}