using ATRIA.Application.Base;
using ATRIA.Application.Features.MessageRetention.Results;
using MediatR;

namespace ATRIA.Application.Features.MessageRetention.Queries;

public record GetMessageRetentionQuery : IRequest<BaseResult<MessageRetentionResult>>;

public record PreviewMessageRetentionQuery(int Years) : IRequest<BaseResult<MessageRetentionPreviewResult>>;