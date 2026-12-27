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
    IRepository<Company> companyRepository,
    LeaveBalanceService balanceService,
    LeaveApproverResolver approverResolver,
    LeaveHistoryFactory historyFactory,
    LeaveNotificationService notifications,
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

        // Kontroller ve kayıt aynı kilidin içinde: çift tıklanan ya da iki sekmeden gelen talepler sırayla işlenir,
        // ikincisi birincinin kaydettiği talebi görür. Bildirim kilidin dışında: e-posta yazılırken kimse beklemesin.
        (LeaveRequest? leave, BaseResult<LeaveRequestResult>? error) = await unitOfWork.ExecuteExclusivelyAsync(
            LeaveLocks.ForBalanceOf(userId), () => CheckAndSaveAsync(request, user, companyId, cancellationToken), cancellationToken);

        if (leave is null)
        {
            return error!;
        }

        // BİLDİRİM: ilk onaylayıcıya e-posta (kuyruktan) ve canlı sinyal
        await notifications.NotifySubmittedAsync(leave, user);

        return BaseResult<LeaveRequestResult>.Success(mapper.Map<LeaveRequestResult>(leave));
    }

    // Talep açılabiliyorsa kaydeder ve Leave döner; açılamıyorsa Error doludur
    private async Task<(LeaveRequest? Leave, BaseResult<LeaveRequestResult>? Error)> CheckAndSaveAsync(
        CreateLeaveRequestCommand request, AppUser user, Guid companyId, CancellationToken cancellationToken)
    {
        Guid userId = user.Id;

        // ---------- 0) BEKLEYEN TALEP SINIRI: aynı anda en fazla N bekleyen talep (şirket ayarı, varsayılan 3) ----------
        // Onaylanan, reddedilen ve iptal edilenler sayılmaz; sadece yönetici ya da İK adımında bekleyenler.
        Company company = (await companyRepository.GetByIdAsync(companyId))!;
        int pendingCount = await leaveRepository.CountAsync(l =>
            l.UserId == userId
            && (l.Status == LeaveStatus.PendingManager || l.Status == LeaveStatus.PendingHumanResources));

        if (pendingCount >= company.MaxPendingLeaveRequests)
        {
            return (null, BaseResult<LeaveRequestResult>.Conflict(
                $"Aynı anda en fazla {company.MaxPendingLeaveRequests} bekleyen talebiniz olabilir. Yenisini açmak için birinin sonuçlanmasını bekleyin ya da birini geri çekin."));
        }

        // ---------- 1) TARİH: yıllık ve mazeret geçmişe alınamaz (hastalık alınabilir, rapor sonradan gelir) ----------
        if (request.Type != LeaveType.Sick && request.StartDate < LeaveRules.TodayInTurkey())
        {
            return (null, BaseResult<LeaveRequestResult>.Fail("StartDate", "Yıllık ve mazeret izni geçmiş bir tarih için alınamaz.", ErrorType.Validation));
        }

        // ---------- 2) GÜN SAYISI: hafta sonu ve şirket tatilleri hariç ----------
        var holidays = await holidayRepository.GetWhereAsync(h => h.Date >= request.StartDate && h.Date <= request.EndDate);
        decimal days = LeaveDayCalculator.Calculate(request.StartDate, request.EndDate, request.HalfDay, holidays.ToDictionary(h => h.Date));

        if (days == 0)
        {
            return (null, BaseResult<LeaveRequestResult>.Fail("StartDate", "Seçilen tarihlerde iş günü yok (hafta sonu ya da tatil).", ErrorType.Validation));
        }

        // ---------- 3) ÇAKIŞMA: bekleyen ya da onaylı bir izinle tarihleri kesişiyor mu? ----------
        // İki aralık kesişir: biri bitmeden diğeri başlıyorsa
        var overlapping = await leaveRepository.GetWhereAsync(l =>
            l.UserId == userId
            && l.StartDate <= request.EndDate && l.EndDate >= request.StartDate
            && (l.Status == LeaveStatus.Approved || l.Status == LeaveStatus.PendingManager || l.Status == LeaveStatus.PendingHumanResources));

        if (overlapping.Any(l => !IsComplementaryHalfDay(l, request)))
        {
            return (null, BaseResult<LeaveRequestResult>.Conflict("Bu tarihlerde bekleyen ya da onaylı bir izniniz var."));
        }

        // ---------- 4) BAKİYE: yıllık izinde bakiye, mazerette şirketin yıllık sınırı ----------
        if (LeaveRules.HasYearlyLimit(request.Type))
        {
            LeaveBalanceResult balance = await balanceService.GetAsync(userId, companyId, request.StartDate.Year);

            if (request.Type == LeaveType.Annual && days > balance.Available)
            {
                return (null, BaseResult<LeaveRequestResult>.Fail("Days", $"Yıllık izin bakiyeniz yetersiz. Bu talep {days:0.#} gün, kullanılabilir bakiyeniz {balance.Available:0.#} gün.", ErrorType.Validation));
            }

            if (request.Type == LeaveType.Excuse && days > balance.ExcuseAvailable)
            {
                return (null, BaseResult<LeaveRequestResult>.Fail("Days", $"Mazeret izni sınırını aşıyor. Bu talep {days:0.#} gün, bu yıl kalan mazeret hakkınız {balance.ExcuseAvailable:0.#} gün.", ErrorType.Validation));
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

        // Geçmiş satırı LeaveHistoryFactory'den: talep sahibinin adı ve rolü o anki haliyle yazılır
        LeaveRequestHistory submitted = await historyFactory.CreateAsync(leave, LeaveAction.Submitted, userId, skipNote);
        leave.History.Add(submitted);

        leaveRepository.Add(leave);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return (leave, null);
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

        // Yöneticinin hesabı aktif değilse karar veremez; talep kimsenin önüne düşmeden beklemesin diye doğrudan İK.
        // "Kim onaylayabilir?" kuralı LeaveApproverResolver'da: ilk adım ile onay yetkisi aynı kuralı kullanır.
        if (await approverResolver.GetDepartmentManagerAsync(user) is null)
        {
            return (LeaveStatus.PendingHumanResources, "Departman yöneticisinin hesabı aktif olmadığı için doğrudan İK onayına gönderildi.");
        }

        return (LeaveStatus.PendingManager, null);
    }
}