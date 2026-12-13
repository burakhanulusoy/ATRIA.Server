using ATRIA.Application.Base;
using ATRIA.Application.Features.Meetings.Results;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Queries;

// Toplantı sayfası: bilgiler, katılımcılar, davetliler, bekleme odası (yetkiye göre)
public record GetMeetingQuery(Guid MeetingId) : IRequest<BaseResult<MeetingDetailResult>>;