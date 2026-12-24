using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Assistant.Helpers;
using ATRIA.Application.Features.Assistant.Models;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Application.Features.Leaves.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using System.Globalization;

namespace ATRIA.Application.Features.Assistant.Services;

// Hazır düğmelerin cevapları. Hepsi Atria'nın kendi kayıtlarından kodla yazılır: yapay zekâya istek gitmez, masrafı yoktur.
public class AssistantAnswerBuilder(
    LeaveBalanceService balanceService,
    IRepository<LeaveRequest> leaveRepository,
    ILeaveReadService leaveReadService,
    IWorkTaskReadService taskReadService,
    ICurrentUserService currentUser)
{
    private const int MaxTasks = 10;
    private const int MaxPeople = 5;

    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    // user: soruyu soran kişi. Herkes sadece kendi iznini ve görevlerini öğrenir.
    public async Task<AssistantContent> BuildAsync(AssistantQuestion question, AppUser user, CancellationToken cancellationToken)
    {
        switch (question)
        {
            case AssistantQuestion.LeaveBalance: return await BuildLeaveBalanceAsync(user);
            case AssistantQuestion.WeekTasks: return await BuildWeekTasksAsync(user, cancellationToken);
            case AssistantQuestion.OnLeaveToday: return await BuildOnLeaveTodayAsync(user, cancellationToken);
            default: throw new ArgumentOutOfRangeException(nameof(question), question, null);
        }
    }

    // ---------- "Kaç gün iznim kaldı?" ----------

    private async Task<AssistantContent> BuildLeaveBalanceAsync(AppUser user)
    {
        int year = AppTimeZone.TodayInTurkey().Year;
        LeaveBalanceResult balance = await balanceService.GetAsync(user.Id, user.CompanyId!.Value, year);

        var lines = new List<AssistantLine> { new(FormatDays(balance.Entitlement), "Yıllık hak") };

        if (balance.CarriedOver != 0)
        {
            lines.Add(new AssistantLine(FormatDays(balance.CarriedOver), "Geçen yıldan devir"));
        }

        if (balance.Adjustments != 0)
        {
            lines.Add(new AssistantLine(FormatDays(balance.Adjustments), "İK düzeltmesi"));
        }

        lines.Add(new AssistantLine(FormatDays(balance.Used), "Kullandığın"));

        if (balance.Pending > 0)
        {
            lines.Add(new AssistantLine(await DescribePendingAsync(user.Id, year, balance.Pending), "Onay bekleyen"));
        }

        string title = balance.Remaining > 0 ? $"{FormatDays(balance.Remaining)}n var." : "Bu yıl için yıllık iznin kalmadı.";
        return new AssistantContent(title, Lines: lines, Action: new AssistantAction(AssistantActionKind.OpenMyLeaves, "İzinlerime git"));
    }

    // Tek talepte tarihi de yazılır: "5 iş günü, 21–25 Aralık"
    private async Task<string> DescribePendingAsync(Guid userId, int year, decimal days)
    {
        var yearStart = new DateOnly(year, 1, 1);
        var yearEnd = new DateOnly(year, 12, 31);

        List<LeaveRequest> pending = await leaveRepository.GetWhereAsync(l =>
            l.UserId == userId
            && l.Type == LeaveType.Annual
            && l.StartDate >= yearStart && l.StartDate <= yearEnd
            && (l.Status == LeaveStatus.PendingManager || l.Status == LeaveStatus.PendingHumanResources));

        return pending.Count == 1
            ? $"{FormatDays(days)}, {AssistantDates.Range(pending[0].StartDate, pending[0].EndDate)}"
            : $"{FormatDays(days)}, {pending.Count} talep";
    }

    // ---------- "Bu hafta görevlerim ne?" ----------

    // Gecikenler + bugünden pazara kadar bitecekler
    private async Task<AssistantContent> BuildWeekTasksAsync(AppUser user, CancellationToken cancellationToken)
    {
        DateOnly today = AppTimeZone.TodayInTurkey();
        DateOnly sunday = today.AddDays((7 - (int)today.DayOfWeek) % 7);

        (IReadOnlyList<WorkTask> overdue, int overdueCount) = await taskReadService.GetUserTasksPageAsync(
            user.Id, WorkTaskFilter.Overdue, today, page: 1, MaxTasks, cancellationToken);
        List<WorkTask> thisWeek = (await taskReadService.GetUserTasksDueBetweenAsync(user.Id, today, sunday, cancellationToken))
            .Where(t => t.Status == WorkTaskStatus.ToDo)
            .ToList();
        int awaitingApproval = (await taskReadService.GetUserTaskCountsAsync(user.Id, today, cancellationToken)).AwaitingApproval;

        List<AssistantLine> lines = overdue
            .Select(t => new AssistantLine($"{t.Title}, {DescribeOverdue(t.DueDate, today)}", "Gecikti", t.Id))
            .Concat(thisWeek.Select(t => new AssistantLine(t.Title, DescribeDueDate(t.DueDate, today), t.Id)))
            .Take(MaxTasks)
            .ToList();
        int hiddenCount = overdueCount + thisWeek.Count - lines.Count;

        if (awaitingApproval > 0)
        {
            lines.Add(new AssistantLine($"{awaitingApproval} görev", "Onay bekleyen"));
        }

        return new AssistantContent(
            DescribeWeek(thisWeek.Count, overdueCount),
            hiddenCount > 0 ? $"ve {hiddenCount} görev daha" : null,
            lines,
            new AssistantAction(AssistantActionKind.OpenMyTasks, "Görevlerime git"));
    }

    private static string DescribeWeek(int weekCount, int overdueCount)
    {
        if (overdueCount == 0)
        {
            return weekCount == 0 ? "Bu hafta bitmesi gereken görevin yok." : $"Bu hafta {weekCount} görevin var.";
        }

        return weekCount == 0
            ? $"{overdueCount} görevin gecikti."
            : $"Bu hafta {weekCount} görevin var, {overdueCount} görevin de gecikti.";
    }

    private static string DescribeOverdue(DateOnly dueDate, DateOnly today)
    {
        return dueDate == today.AddDays(-1) ? "dün bitmeliydi" : $"{AssistantDates.On(dueDate)} bitmeliydi";
    }

    private static string DescribeDueDate(DateOnly dueDate, DateOnly today)
    {
        if (dueDate == today)
        {
            return "Bugün";
        }

        return dueDate == today.AddDays(1) ? "Yarın" : AssistantDates.DayName(dueDate);
    }

    // ---------- "Bugün kim izinli?" ----------

    // İK ve müdür bütün şirketi, diğerleri kendi departmanını görür. İznin türü ve nedeni YAZILMAZ.
    private async Task<AssistantContent> BuildOnLeaveTodayAsync(AppUser user, CancellationToken cancellationToken)
    {
        bool seesCompany = currentUser.IsInRole(RoleNames.Manager) || currentUser.IsInRole(RoleNames.HumanResources);

        // Departman boş gönderilirse sorgu bütün şirketi getirir: departmanı olmayan çalışan için burada durulur
        if (!seesCompany && user.DepartmentId is null)
        {
            return new AssistantContent("Bir departmana bağlı olmadığın için gösterebileceğim kimse yok.");
        }

        Guid? departmentId = seesCompany ? null : user.DepartmentId;
        DateOnly today = AppTimeZone.TodayInTurkey();

        ILookup<Guid, LeaveRow> leaves = (await leaveReadService.GetLeavesAsync(
            [LeaveStatus.Approved], today, today, departmentId, cancellationToken)).ToLookup(l => l.UserId);
        IReadOnlyList<CalendarPersonRow> people = await leaveReadService.GetCalendarPeopleAsync(
            user.CompanyId!.Value, departmentId, cancellationToken);   // Ayrılmış kişiler burada yok

        List<AssistantLine> lines = people
            .Where(p => leaves.Contains(p.Id))
            .Select(p => new AssistantLine($"{p.FirstName} {p.LastName}{DescribeHalfDay(leaves[p.Id])}"))
            .ToList();

        string place = seesCompany ? "şirkette" : "departmanında";
        if (lines.Count == 0)
        {
            return new AssistantContent($"Bugün {place} izinli kimse yok.");
        }

        int hiddenCount = lines.Count - MaxPeople;
        return new AssistantContent(
            $"Bugün {place} {lines.Count} kişi izinli.",
            hiddenCount > 0 ? $"ve {hiddenCount} kişi daha" : null,
            lines.Take(MaxPeople).ToList());
    }

    // Yarım gün izinli kişi günün kalanında çalışıyor: " (öğleden sonra)"
    private static string DescribeHalfDay(IEnumerable<LeaveRow> leavesToday)
    {
        List<LeaveRow> rows = leavesToday.ToList();
        return rows.Count == 1 && rows[0].HalfDay is HalfDayPart part
            ? $" ({DisplayNames.ForHalfDay(part).ToLower(Turkish)})"
            : string.Empty;
    }

    // "24 iş günü", "4,5 iş günü"
    private static string FormatDays(decimal days)
    {
        return $"{days.ToString("0.##", Turkish)} iş günü";
    }
}