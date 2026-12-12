using ATRIA.Application.Base;
using ATRIA.Application.Features.Leaves.Results;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Queries;

// "İzinlerim" takvimi: kendi izinleri + departmandan izinliler (sadece ad ve tarih)
public record GetMyLeaveCalendarQuery(int Year, int Month) : IRequest<BaseResult<MyLeaveCalendarResult>>;
