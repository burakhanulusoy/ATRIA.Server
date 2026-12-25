using ATRIA.Application.Base;
using ATRIA.Application.Features.MessageRetention.Results;
using MediatR;

namespace ATRIA.Application.Features.MessageRetention.Commands;

// Şu anki süre gönderilirse bekleyen kısaltmadan vazgeçilir ("7 yılda kalsın")
public record ChangeMessageRetentionCommand(int Years) : IRequest<BaseResult<MessageRetentionResult>>;

public record PauseMessageDeletionCommand : IRequest<BaseResult<MessageRetentionResult>>;

public record ResumeMessageDeletionCommand : IRequest<BaseResult<MessageRetentionResult>>;