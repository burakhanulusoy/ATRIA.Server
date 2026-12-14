using ATRIA.Application.Base;
using ATRIA.Application.Features.Calls.Results;
using MediatR;

namespace ATRIA.Application.Features.Calls.Commands;

// Özel sohbetteki kişiyi ara ("Görüntülü ara"). Arayan hemen odaya girer, arananda çalar.
public record StartCallCommand(Guid ConversationId) : IRequest<BaseResult<CallJoinResult>>;