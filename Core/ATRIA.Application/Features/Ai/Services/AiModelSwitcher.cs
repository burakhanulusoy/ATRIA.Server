using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Ai.Commands;
using ATRIA.Application.Features.Ai.Helpers;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Results;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using System.Globalization;

namespace ATRIA.Application.Features.Ai.Services;

// Bir işin modelini değiştiren TEK yer ("Bu modele geç" ve "Önceki modele dön").
// Yeni olan her model (ana ya da yedek) geçmeden önce denenir; çalışmazsa hiçbir şey değişmez.
public class AiModelSwitcher(
    AiConfiguration configuration,
    AiModelTester tester,
    IRepository<AiModelSetting> modelRepository,
    AiStatusMonitor status,
    IMeetingNotesScheduler scheduler,
    IAuditLog auditLog,
    IUnitOfWork unitOfWork)
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public async Task<BaseResult<AiModelResult>> SwitchAsync(AiJob job, AiPricedModel main, AiPricedModel? fallback, CancellationToken cancellationToken)
    {
        AiKey? key = await configuration.GetKeyAsync();
        if (key is null)
        {
            return BaseResult<AiModelResult>.Fail(AiTexts.ForFailure(AiFailureKind.NoKey, null));
        }

        AiJobModels before = await configuration.GetModelsAsync(job);

        if (main.Name != before.Main.Name)
        {
            (AiModelTestResult test, _) = await tester.TestAsync(key, job, main, cancellationToken);
            if (!test.Succeeded)
            {
                return BaseResult<AiModelResult>.Fail(nameof(ChangeAiModelCommand.Model), test.Error!);
            }
        }

        if (fallback is not null && fallback.Name != before.Fallback?.Name)
        {
            (AiModelTestResult test, _) = await tester.TestAsync(key, job, fallback, cancellationToken);
            if (!test.Succeeded)
            {
                return BaseResult<AiModelResult>.Fail(nameof(ChangeAiModelCommand.FallbackModel), test.Error!);
            }
        }

        var changes = new AuditChangeList();
        changes.Track("Model", before.Main.Name, main.Name);
        changes.Track("Giriş fiyatı", Money(before.Main.Price.Input), Money(main.Price.Input));
        changes.Track("Çıkış fiyatı", Money(before.Main.Price.Output), Money(main.Price.Output));
        changes.Track("Yedek model", before.Fallback?.Name, fallback?.Name);

        if (changes.HasChanges)
        {
            await SaveAsync(job, main, fallback, changes, cancellationToken);

            await status.ResetJobAsync(job);


            if (job == AiJob.Search)
            {
                scheduler.RefreshMemories();   // Eski modelin sayıları yeni modelle karşılaştırılamaz
            }

        }

        AiJobModels after = await configuration.GetModelsAsync(job);
        return BaseResult<AiModelResult>.Success(AiResultMapper.ToResult(after, await configuration.GetKnownModelsAsync(job)));
    }

    private async Task SaveAsync(AiJob job, AiPricedModel main, AiPricedModel? fallback, AuditChangeList changes, CancellationToken cancellationToken)
    {
        AiModelSetting? current = await modelRepository.GetFirstAsync(s => s.Job == job && s.EndedAt == null);
        if (current is not null)
        {
            current.EndedAt = DateTime.UtcNow;
        }

        var setting = new AiModelSetting
        {
            Job = job,
            Model = main.Name,
            InputPrice = main.Price.Input,
            OutputPrice = main.Price.Output,
            FallbackModel = fallback?.Name
        };
        modelRepository.Add(setting);

        await auditLog.AddAsync(new AuditEntry
        {
            Event = AuditEvents.AiModelChanged,
            TargetType = AuditTargetType.AiSettings,
            TargetId = setting.Id,
            TargetName = AiTexts.JobName(job),
            Summary = changes.BuildSummary(),
            Changes = changes.Items
        }, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static string? Money(decimal? value)
    {
        return value is null ? null : $"${value.Value.ToString("0.######", Turkish)}";
    }
}