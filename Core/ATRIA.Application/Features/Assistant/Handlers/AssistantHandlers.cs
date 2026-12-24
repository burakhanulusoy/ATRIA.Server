using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Ai.Models;
using ATRIA.Application.Features.Assistant.Commands;
using ATRIA.Application.Features.Assistant.Helpers;
using ATRIA.Application.Features.Assistant.Models;
using ATRIA.Application.Features.Assistant.Queries;
using ATRIA.Application.Features.Assistant.Results;
using ATRIA.Application.Features.Assistant.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Assistant.Handlers;

// Atria Asistan sohbeti. Bütün işlemler token'daki kişinin kendi sohbetinde yapılır.

public class GetAssistantSummaryHandler(
    IAssistantMessageStore store,
    AssistantMessageCodec codec,
    UserManager<AppUser> userManager,
    ICurrentUserService currentUser) : IRequestHandler<GetAssistantSummaryQuery, BaseResult<AssistantSummaryResult>>
{
    public async Task<BaseResult<AssistantSummaryResult>> Handle(GetAssistantSummaryQuery request, CancellationToken cancellationToken)
    {
        AppUser user = (await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString()))!;

        AssistantMessage? last = (await store.GetPageAsync(user.Id, beforeSequence: null, take: 1, cancellationToken)).FirstOrDefault();
        int unreadCount = await store.CountUnreadAsync(user.Id, cancellationToken);

        return BaseResult<AssistantSummaryResult>.Success(new AssistantSummaryResult(
            unreadCount,
            last is null ? null : codec.Read(last).Title,
            last?.CreatedAt,
            user.AssistantMuted));
    }
}

public class GetAssistantHelpHandler : IRequestHandler<GetAssistantHelpQuery, BaseResult<IReadOnlyList<AssistantHelpTopic>>>
{
    public Task<BaseResult<IReadOnlyList<AssistantHelpTopic>>> Handle(GetAssistantHelpQuery request, CancellationToken cancellationToken)
    {
        return Task.FromResult(BaseResult<IReadOnlyList<AssistantHelpTopic>>.Success(AssistantHelpTopics.All));
    }
}

public class GetAssistantMessagesHandler(
    IAssistantMessageStore store,
    AssistantMessageCodec codec,
    IAssistantRatingStore ratingStore,
    AssistantQuota quota,
    UserManager<AppUser> userManager,
    ICurrentUserService currentUser) : IRequestHandler<GetAssistantMessagesQuery, BaseResult<AssistantMessagesResult>>
{
    private const int DefaultTake = 50;

    public async Task<BaseResult<AssistantMessagesResult>> Handle(GetAssistantMessagesQuery request, CancellationToken cancellationToken)
    {
        AppUser user = (await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString()))!;

        // Bir fazlası istenir: geldiyse daha eski mesaj var
        int take = request.Take ?? DefaultTake;
        List<AssistantMessage> messages = await store.GetPageAsync(user.Id, request.BeforeSequence, take + 1, cancellationToken);

        bool hasMore = messages.Count > take;
        if (hasMore)
        {
            messages.RemoveAt(0);   // Eskiden yeniye sıralı: fazladan gelen en eski mesaj başta
        }

        IReadOnlyDictionary<Guid, AssistantRating> ratings = await ratingStore.GetAsync(messages.Select(m => m.Id).ToList(), cancellationToken);

        return BaseResult<AssistantMessagesResult>.Success(new AssistantMessagesResult(
            messages.Select(m => codec.ToResult(m, ratings.TryGetValue(m.Id, out AssistantRating rating) ? rating : null)).ToList(),
            hasMore,
            hasMore ? null : AssistantTexts.Welcome(user.FirstName),
            await quota.GetStateAsync(user, cancellationToken)));
    }
}

public class AskAssistantHandler(
    IAssistantMessageStore store,
    AssistantMessageCodec codec,
    AssistantAnswerBuilder answerBuilder,
    AssistantTextAnswerer textAnswerer,
    AssistantQuota quota,
    AssistantMessenger messenger,
    UserManager<AppUser> userManager,
    ICurrentUserService currentUser) : IRequestHandler<AskAssistantCommand, BaseResult<AssistantAnswerResult>>
{
    public async Task<BaseResult<AssistantAnswerResult>> Handle(AskAssistantCommand request, CancellationToken cancellationToken)
    {
        AppUser user = (await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString()))!;

        // Önce cevap: hazırlanamazsa sohbette cevapsız bir soru kalmasın
        string questionText;
        AssistantContent answerContent;

        if (request.Question is AssistantQuestion question)
        {
            questionText = AssistantTexts.ForQuestion(question);
            answerContent = await answerBuilder.BuildAsync(question, user, cancellationToken);
        }
        else
        {
            questionText = request.Text!.Trim();
            BaseResult<AssistantContent> answer = await AnswerTextAsync(questionText, user, cancellationToken);
            if (!answer.IsSuccessful)
            {
                return new BaseResult<AssistantAnswerResult> { Errors = answer.Errors, ErrorType = answer.ErrorType };
            }

            answerContent = answer.Data!;
        }

        AssistantMessage questionMessage = await SaveAsync(
            user, AssistantMessageKind.Question, new AssistantContent(questionText), cancellationToken);
        AssistantMessage answerMessage = await SaveAsync(user, AssistantMessageKind.Answer, answerContent, cancellationToken);

        // Kişinin diğer sekmeleri de görsün
        await messenger.PublishAsync(user.Id, newMessage: null);

        return BaseResult<AssistantAnswerResult>.Success(new AssistantAnswerResult(
            codec.ToResult(questionMessage), codec.ToResult(answerMessage), await quota.GetStateAsync(user, cancellationToken)));
    }

    // Hak yapay zekâya gitmeden önce ayrılır, cevap verilemezse geri verilir
    private async Task<BaseResult<AssistantContent>> AnswerTextAsync(string text, AppUser user, CancellationToken cancellationToken)
    {
        string? refusal = await quota.TryTakeAsync(user, cancellationToken);
        if (refusal is not null)
        {
            return BaseResult<AssistantContent>.Conflict(refusal);
        }

        bool isAnswered = false;
        try
        {
            AiAnswer<AssistantContent> answer = await textAnswerer.AnswerAsync(text, user, cancellationToken);
            isAnswered = answer.Succeeded;

            return answer.Succeeded
                ? BaseResult<AssistantContent>.Success(answer.Value!)
                : BaseResult<AssistantContent>.Conflict(AssistantTexts.ForFailure(answer.Failure!.Value));
        }
        finally
        {
            if (!isAnswered)
            {
                await quota.GiveBackAsync(user);
            }
        }
    }

    // Kişi sohbetin başında: soru ve cevap okunmamış sayılmaz
    private async Task<AssistantMessage> SaveAsync(
        AppUser user, AssistantMessageKind kind, AssistantContent content, CancellationToken cancellationToken)
    {
        AssistantMessage message = codec.Create(user.CompanyId!.Value, user.Id, kind, content);
        message.ReadAt = DateTime.UtcNow;
        await store.AddAndSaveAsync(message, cancellationToken);
        return message;
    }
}

// Kişi sadece KENDİ sohbetindeki cevaba oy verir. Kimin verdiği kaydedilmez.
public class RateAssistantAnswerHandler(
    IAssistantMessageStore store,
    IAssistantRatingStore ratingStore,
    AssistantMessageCodec codec,
    ICurrentUserService currentUser) : IRequestHandler<RateAssistantAnswerCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(RateAssistantAnswerCommand request, CancellationToken cancellationToken)
    {
        AssistantMessage? message = await store.FindAsync(currentUser.UserId!.Value, request.MessageId, cancellationToken);
        if (message is null)
        {
            return BaseResult<bool>.NotFound("Mesaj bulunamadı.");
        }

        if (!codec.Read(message).CanRate)
        {
            return BaseResult<bool>.Conflict("Bu mesaja oy verilemez.");
        }

        await ratingStore.SaveAsync(message.CompanyId, message.Id, request.Rating!.Value, cancellationToken);
        return BaseResult<bool>.Success(true);
    }
}

public class MarkAssistantReadHandler(
    IAssistantMessageStore store,
    AssistantMessenger messenger,
    ICurrentUserService currentUser) : IRequestHandler<MarkAssistantReadCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(MarkAssistantReadCommand request, CancellationToken cancellationToken)
    {
        Guid userId = currentUser.UserId!.Value;

        if (await store.MarkReadAsync(userId, request.Sequence!.Value, DateTime.UtcNow, cancellationToken) > 0)
        {
            await messenger.PublishAsync(userId, newMessage: null);
        }

        return BaseResult<bool>.Success(true);
    }
}

// Sessizde mesaj yine gelir; sadece ses ve masaüstü bildirimi olmaz (bunu Angular uygular)
public class UpdateAssistantSettingsHandler(
    UserManager<AppUser> userManager,
    ICurrentUserService currentUser) : IRequestHandler<UpdateAssistantSettingsCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(UpdateAssistantSettingsCommand request, CancellationToken cancellationToken)
    {
        AppUser user = (await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString()))!;
        user.AssistantMuted = request.IsMuted!.Value;

        IdentityResult saved = await userManager.UpdateAsync(user);
        return saved.Succeeded ? BaseResult<bool>.Success(true) : BaseResult<bool>.Fail(saved.Errors);
    }
}

public class ClearAssistantChatHandler(
    IAssistantMessageStore store,
    AssistantMessenger messenger,
    ICurrentUserService currentUser) : IRequestHandler<ClearAssistantChatCommand, BaseResult<bool>>
{
    public async Task<BaseResult<bool>> Handle(ClearAssistantChatCommand request, CancellationToken cancellationToken)
    {
        Guid userId = currentUser.UserId!.Value;

        await store.DeleteAllAsync(userId, cancellationToken);
        await messenger.PublishAsync(userId, newMessage: null);

        return BaseResult<bool>.Success(true);
    }
}