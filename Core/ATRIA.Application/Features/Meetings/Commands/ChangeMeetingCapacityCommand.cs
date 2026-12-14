using ATRIA.Application.Base;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Commands;

// Toplantı sırasında kapasiteyi değiştir (en fazla 50, bağlı kişi sayısının altına inemez)
public record ChangeMeetingCapacityCommand(Guid MeetingId, int Capacity) : IRequest<BaseResult<int>>;