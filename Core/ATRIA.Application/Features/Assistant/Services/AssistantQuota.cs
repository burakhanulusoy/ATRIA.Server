using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Ai.Services;
using ATRIA.Application.Features.Assistant.Helpers;
using ATRIA.Application.Features.Assistant.Results;
using ATRIA.Domain.Entities;

namespace ATRIA.Application.Features.Assistant.Services;

// Kişinin günlük soru hakkı. Yapay zekâya giden HER soru düşer ("bilgi bulamadım" dahil);
// hazır düğmeler ve hata yüzünden cevapsız kalan sorular düşmez.
public class AssistantQuota(CompanyAiAccess aiAccess, IAssistantQuestionCounter counter)
{
    // Yazı kutusunun durumu ve kalan hak
    public async Task<AssistantAskState> GetStateAsync(AppUser user, CancellationToken cancellationToken)
    {
        CompanyAiState? ai = await aiAccess.GetAsync(user.CompanyId!.Value, cancellationToken);
        int usedToday = await counter.GetAsync(user.Id, AppTimeZone.TodayInTurkey(), cancellationToken);

        return AssistantTexts.AskState(ai, usedToday);
    }

    // Soru yapay zekâya gitmeden ÖNCE bir hak ayırır. Dönen metin doluysa soru sorulamaz, nedeni odur.
    public async Task<string?> TryTakeAsync(AppUser user, CancellationToken cancellationToken)
    {
        CompanyAiState? ai = await aiAccess.GetAsync(user.CompanyId!.Value, cancellationToken);

        if (ai?.Status == CompanyAiStatus.LimitReached)
        {
            return AssistantTexts.ForFailure(AiFailureKind.LimitReached);
        }

        if (ai?.Status != CompanyAiStatus.Active)
        {
            return AssistantTexts.ForFailure(AiFailureKind.CompanyClosed);
        }

        bool isTaken = await counter.TryIncrementAsync(
            ai.Company.Id, user.Id, AppTimeZone.TodayInTurkey(), ai.DailyQuestionLimit, cancellationToken);
        return isTaken ? null : AssistantTexts.NoQuestionsLeft;
    }

    public async Task GiveBackAsync(AppUser user)
    {
        await counter.DecrementAsync(user.Id, AppTimeZone.TodayInTurkey());
    }
}