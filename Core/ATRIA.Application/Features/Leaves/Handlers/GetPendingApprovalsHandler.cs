using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Leaves.Queries;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Application.Features.Leaves.Services;
using ATRIA.Domain.Enums;
using AutoMapper;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Handlers;

// "İzin onayları" sol listesi: SADECE giriş yapan kişinin onayını bekleyenler, en eski talep üstte.
// Departman yöneticisi kendi ekibinin yönetici adımındaki taleplerini, İK İK adımındakileri (ve aktif yöneticisi
// olmayan departmanların taleplerini) görür. Onaylayıcı olmayan biri boş liste alır.
public class GetPendingApprovalsHandler(
    ILeaveReadService leaveReadService,
    LeaveApproverResolver approverResolver,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<GetPendingApprovalsQuery, BaseResult<List<LeaveApprovalItemResult>>>
{
    private static readonly LeaveStatus[] PendingStatuses = [LeaveStatus.PendingManager, LeaveStatus.PendingHumanResources];

    public async Task<BaseResult<List<LeaveApprovalItemResult>>> Handle(GetPendingApprovalsQuery request, CancellationToken cancellationToken)
    {
        Guid userId = currentUser.UserId!.Value;

        // Onaylayıcı rehberi BİR KEZ yüklenir; her talep bellekte sorulur (talep başına veritabanına gidilmez)
        LeaveApproverDirectory directory = await approverResolver.LoadAsync(currentUser.CompanyId!.Value);

        IReadOnlyList<LeaveRow> pending = await leaveReadService.GetLeavesAsync(PendingStatuses, null, null, request.DepartmentId, cancellationToken);

        List<LeaveRow> mine = pending
            .Where(r => directory.IsApprover(userId, r.Status, r.UserId, r.DepartmentId))
            .OrderBy(r => r.CreatedAt)
            .ToList();

        return BaseResult<List<LeaveApprovalItemResult>>.Success(mapper.Map<List<LeaveApprovalItemResult>>(mine));
    }
}