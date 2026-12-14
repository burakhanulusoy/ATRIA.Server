using ATRIA.Application.Base;
using ATRIA.Application.Features.Meetings.Results;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Queries;

// Toplantının görev listesi, bakan kişiye göre (red ve iptal istekleri sadece yönetici ve görevin sahibine)
public record GetMeetingTasksQuery(Guid MeetingId) : IRequest<BaseResult<List<MeetingTaskResult>>>;