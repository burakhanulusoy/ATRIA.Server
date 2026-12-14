using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Meetings.Helpers;
using ATRIA.Application.Features.Meetings.Queries;
using ATRIA.Application.Features.Meetings.Results;
using ATRIA.Application.Features.Meetings.Services;
using AutoMapper;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Handlers;

// Toplantı geçmişi (toplantı tablosu). Görünürlük sorguda (MeetingHistoryPolicy ile aynı kural).
public class GetMeetingHistoryHandler(
    MeetingHistoryAccess historyAccess,
    IMeetingReadService meetingReadService,
    IMapper mapper) : IRequestHandler<GetMeetingHistoryQuery, BaseResult<PagedResult<MeetingHistoryItemResult>>>
{
    private const int PageSize = 10;

    public async Task<BaseResult<PagedResult<MeetingHistoryItemResult>>> Handle(GetMeetingHistoryQuery request, CancellationToken cancellationToken)
    {
        MeetingHistoryViewer? viewer = await historyAccess.LoadViewerAsync();
        if (viewer is null)
        {
            return BaseResult<PagedResult<MeetingHistoryItemResult>>.Forbidden("Bu işlem için bir şirkete bağlı olmalısınız.");
        }

        var (from, to) = MeetingHistoryDates.Resolve(request.From, request.To, AppTimeZone.TodayInTurkey());
        MeetingHistoryFilter filter = MeetingHistoryDates.ToFilter(from, to, request.Type, request.DepartmentId, request.Search);

        int page = request.Page ?? 1;
        var (rows, totalCount) = await meetingReadService.GetHistoryPageAsync(
            MeetingHistoryPolicy.ToScope(viewer), filter, page, PageSize, cancellationToken);

        return BaseResult<PagedResult<MeetingHistoryItemResult>>.Success(new PagedResult<MeetingHistoryItemResult>
        {
            Items = mapper.Map<List<MeetingHistoryItemResult>>(rows),
            TotalCount = totalCount,
            Page = page,
            PageSize = PageSize
        });
    }
}