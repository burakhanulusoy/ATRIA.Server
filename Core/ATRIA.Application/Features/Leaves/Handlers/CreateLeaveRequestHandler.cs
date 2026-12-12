using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Leaves.Commands;
using ATRIA.Application.Features.Leaves.Helpers;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Application.Features.Leaves.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using AutoMapper;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.Leaves.Handlers;

public class CreateLeaveRequestHandler(
    UserManager<AppUser> userManager,
    IRepository<LeaveRequest> leaveRepository,
    IRepository<CompanyHoliday> holidayRepository,
    IRepository<Department> departmentRepository,
    LeaveBalanceService balanceService,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IMapper mapper) : IRequestHandler<CreateLeaveRequestCommand, BaseResult<LeaveRequestResult>>
{
    public async Task<BaseResult<LeaveRequestResult>> Handle(CreateLeaveRequestCommand request, CancellationToken cancellationToken)
    {
        Guid userId = currentUser.UserId!.Value;
        Guid companyId = currentUser.CompanyId!.Value;

        AppUser? user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return BaseResult<LeaveRequestResult>.NotFound("Kullanıcı bulunamadı.");
        }

        // ---------- 1) TARİH: yıllık ve mazeret geçmişe alınamaz (hastalık alınabilir, rapor sonradan gelir) ----------
        if (request.Type != LeaveType.Sick && request.StartDate < LeaveRules.TodayInTurkey())
        {
            return BaseResult<LeaveRequestResult>.Fail("StartDate", "Yıllık ve mazeret izni geçmiş bir tarih için alınamaz.", ErrorType.Validation);
        }

        // ---------- 2) GÜN SAYISI: hafta sonu ve şirket tatilleri hariç ----------
        var holidays = await holidayRepository.GetWhereAsync(h => h.Date >= request.StartDate && h.Date <= request.EndDate);
        decimal days = LeaveDayCalculator.Calculate(request.StartDate, request.EndDate, request.HalfDay, holidays.ToDictionary(h => h.Date));

        if (days == 0)
        {
            return BaseResult<LeaveRequestResult>.Fail("StartDate", "Seçilen tarihlerde iş günü yok (hafta sonu ya da tatil).", ErrorType.Validation);
        }

        // ---------- 3) ÇAKIŞMA: bekleyen ya da onaylı bir izinle tarihleri kesişiyor mu? ----------
        // İki aralık kesişir: biri bitmeden diğeri başlıyorsa
        var overlapping = await leaveRepository.GetWhereAsync(l =>
            l.UserId == userId
            && l.StartDate <= request.EndDate && l.EndDate >= request.StartDate
            && (l.Status == LeaveStatus.Approved || l.Status == LeaveStatus.PendingManager || l.Status == LeaveStatus.PendingHumanResources));

        if (overlapping.Any(l => !IsComplementaryHalfDay(l, request)))
        {
            return BaseResult<LeaveRequestResult>.Conflict("Bu tarihlerde bekleyen ya da onaylı bir izniniz var.");
        }

        // ---------- 4) BAKİYE: yıllık izinde bakiye, mazerette şirketin yıllık sınırı ----------
        if (LeaveRules.HasYearlyLimit(request.Type))
        {
            LeaveBalanceResult balance = await balanceService.GetAsync(userId, companyId, request.StartDate.Year);

            if (request.Type == LeaveType.Annual && days > balance.Available)
            {
                return BaseResult<LeaveRequestResult>.Fail("Days", $"Yıllık izin bakiyeniz yetersiz. Bu talep {days:0.#} gün, kullanılabilir bakiyeniz {balance.Available:0.#} gün.", ErrorType.Validation);
            }

            if (request.Type == LeaveType.Excuse && days > balance.ExcuseAvailable)
            {
                return BaseResult<LeaveRequestResult>.Fail("Days", $"Mazeret izni sınırını aşıyor. Bu talep {days:0.#} gün, bu yıl kalan mazeret hakkınız {balance.ExcuseAvailable:0.#} gün.", ErrorType.Validation);
            }
        }

        // ---------- 5) İLK ONAY ADIMI ----------
        (LeaveStatus firstStatus, string? skipNote) = await GetFirstStepAsync(user);

        // ---------- 6) KAYDET: talep + geçmişin ilk satırı ----------
        var leave = new LeaveRequest
        {
            CompanyId = companyId,
            UserId = userId,
            Type = request.Type,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            HalfDay = request.HalfDay,
            Days = days,
            Reason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim(),
            Status = firstStatus
        };

        leave.History.Add(new LeaveRequestHistory
        {
            CompanyId = companyId,
            Action = LeaveAction.Submitted,
            ActorId = userId,
            Note = skipNote
        });

        leaveRepository.Add(leave);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Onaylayıcıya e-posta ve canlı bildirim 5. adımda eklenecek
        return BaseResult<LeaveRequestResult>.Success(mapper.Map<LeaveRequestResult>(leave));
    }

    // Aynı güne biri sabah biri öğleden sonra iki yarım gün izni çakışma sayılmaz
    private static bool IsComplementaryHalfDay(LeaveRequest existing, CreateLeaveRequestCommand request)
    {
        return existing.HalfDay.HasValue && request.HalfDay.HasValue && existing.HalfDay != request.HalfDay;
    }

    // Talep kimde başlar? Departman yöneticisi adımı atlanacaksa sebebi geçmişe not olarak yazılır.
    private async Task<(LeaveStatus Status, string? Note)> GetFirstStepAsync(AppUser user)
    {
        // Departmanı yok (örneğin müdür): doğrudan İK
        if (user.DepartmentId is null)
        {
            return (LeaveStatus.PendingHumanResources, "Departmanı olmadığı için doğrudan İK onayına gönderildi.");
        }

        Department? department = await departmentRepository.GetByIdAsync(user.DepartmentId.Value);

        if (department?.ManagerId is null)
        {
            return (LeaveStatus.PendingHumanResources, "Departmanın yöneticisi olmadığı için doğrudan İK onayına gönderildi.");
        }

        // Yönetici kendi talebini onaylayamaz
        if (department.ManagerId == user.Id)
        {
            return (LeaveStatus.PendingHumanResources, "Departman yöneticisinin kendi talebi; doğrudan İK onayına gönderildi.");
        }

        return (LeaveStatus.PendingManager, null);
    }
}