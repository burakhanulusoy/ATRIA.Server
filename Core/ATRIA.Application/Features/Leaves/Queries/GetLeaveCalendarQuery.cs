using ATRIA.Application.Base;
using ATRIA.Application.Features.Leaves.Results;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Queries;

// "İzin onayları" takvimi: bir ayın ekip tablosu. Departman yöneticisi kendi departmanını, İK ve müdür hepsini görür.
public record GetLeaveCalendarQuery(int Year, int Month, Guid? DepartmentId) : IRequest<BaseResult<LeaveCalendarResult>>;
