using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Leaves.Helpers;
using ATRIA.Application.Features.Leaves.Queries;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;

namespace ATRIA.Application.Features.Leaves.Handlers;

public class GetLeaveDocumentHandler(
    IRepository<LeaveRequest> leaveRepository,
    IRepository<Department> departmentRepository,
    IDocumentStorage documentStorage,
        IAuditLog auditLog,
    ICurrentUserService currentUser) : IRequestHandler<GetLeaveDocumentQuery, BaseResult<LeaveDocumentLinkResult>>
{
    public async Task<BaseResult<LeaveDocumentLinkResult>> Handle(GetLeaveDocumentQuery request, CancellationToken cancellationToken)
    {
        // Talep sahibi de yüklenir: departman yöneticisini bulmak için departmanı lazım
        LeaveRequest? leave = await leaveRepository.GetFirstAsync(l => l.Id == request.LeaveRequestId, l => l.User);
        if (leave is null || leave.DocumentStorageKey is null)
        {
            return BaseResult<LeaveDocumentLinkResult>.NotFound("Belge bulunamadı.");
        }

        if (!await CanOpenAsync(leave, currentUser.UserId!.Value))
        {
            return BaseResult<LeaveDocumentLinkResult>.Forbidden("Bu belgeyi açma yetkiniz yok.");
        }

        string url = await documentStorage.GetDownloadUrlAsync(leave.DocumentStorageKey, leave.DocumentFileName!, cancellationToken);


        // İşlem kaydı (talep sahibinin kendi belgesi hariç). Kayıt yazılamazsa bağlantı verilmez.
        // Hastalık izninde dosya adı da yazılmaz ("hastane_raporu.pdf" sağlık bilgisi verebilir).
        if (leave.UserId != currentUser.UserId)
        {
            var details = new List<AuditLogDetail>();
            if (leave.Type != LeaveType.Sick)
            {
                details.Add(new AuditLogDetail { Label = "Dosya", Value = leave.DocumentFileName! });
            }

            await auditLog.AddAndSaveAsync(
                LeaveAuditEntries.Create(AuditEvents.LeaveDocumentViewed, leave.User, leave, "İzin belgesi açıldı", details),
                cancellationToken);
        }

        return BaseResult<LeaveDocumentLinkResult>.Success(new LeaveDocumentLinkResult(url, leave.DocumentFileName!));
    }

    // Talep sahibi ve İK: her türde.
    // Müdür ve kişinin departman yöneticisi: hastalık DIŞINDAKİ türlerde (hastalık belgesi özel nitelikli veri, KVKK).
    private async Task<bool> CanOpenAsync(LeaveRequest leave, Guid viewerId)
    {
        if (leave.UserId == viewerId || currentUser.IsInRole(RoleNames.HumanResources))
        {
            return true;
        }

        if (leave.Type == LeaveType.Sick)
        {
            return false;
        }

        if (currentUser.IsInRole(RoleNames.Manager))
        {
            return true;
        }

        if (leave.User.DepartmentId is null)
        {
            return false;
        }

        Department? department = await departmentRepository.GetByIdAsync(leave.User.DepartmentId.Value);
        return department is not null && department.ManagerId == viewerId;
    }
}