using ATRIA.Application.Base;
using ATRIA.Application.Features.Meetings.Results;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Queries;

// Tutanak paneli: toplantı bilgisi, katılımcılar, görevler ve (yetkiye göre) görev olayları
public record GetMeetingMinutesQuery(Guid Id) : IRequest<BaseResult<MeetingMinutesResult>>;