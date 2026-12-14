using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.WorkTasks.Commands;

// Onay bekleyen toplantı görevini onayla: "Yapıldı" olur ve o tarihte öyle kalır (sadece o anki onaylayıcı)
public record ApproveTaskCommand(Guid Id) : IRequest<BaseResult<bool>>;