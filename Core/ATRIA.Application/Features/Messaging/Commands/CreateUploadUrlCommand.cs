using ATRIA.Application.Base;
using ATRIA.Application.Features.Messaging.Results;
using MediatR;

namespace ATRIA.Application.Features.Messaging.Commands;

public record CreateUploadUrlCommand(Guid ConversationId, string FileName, string ContentType, long SizeInBytes) : IRequest<BaseResult<UploadUrlResult>>;