using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Assistant.Helpers;
using ATRIA.Application.Features.Leaves.Helpers;
using ATRIA.Application.Features.Leaves.Results;
using ATRIA.Application.Helpers;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Leaves.Services;

// CanSeeTasks: talep sahibinin toplantı görevlerini görebilir mi (departman yöneticisi ve müdür)
public record LeaveAdviceViewer(Guid UserId, bool IsDepartmentManager, bool CanSeeTasks);

// İzin danışmanı (onaylı Approvals, ApprovalsHR ve LeaveNew tasarımları). Atria'nın kayıtlarından kodla hazırlanır,
// yapay zekâya istek gitmez. Sadece bilgi verir.
//   Yönetici adımı: departmanda kim izinli, kişinin o tarihlerde biten görevleri, ekipte kaç kişi kalıyor, günlük tablo
//   İK adımı:       hak yeterli mi, tatile denk geliyor mu, başka talebi var mı, şirkette kaç kişi izinli
//   Talep açan:     kendi görevleri ve departmandan izinliler
// Kişisel görevler onaylayana ASLA yazılmaz. Başkasının izninin türü ve nedeni hiçbir yerde yazılmaz.
public class LeaveAdvisor(
    ILeaveReadService leaveReadService,
    IWorkTaskReadService taskReadService,
    LeaveBalanceService balanceService,
    IRepository<LeaveRequest> leaveRepository,
    IRepository<CompanyHoliday> holidayRepository)
{
    private const int MaxTableDays = 10;
    private const int MaxNames = 5;
    private const int MaxTasks = 3;

    // ---------- TALEP AÇANA ----------

    public async Task<LeaveAdviceResult> AdviseRequesterAsync(
        AppUser user, string? managerName, DateOnly start, DateOnly end, CancellationToken cancellationToken)
    {
        var notes = new List<LeaveAdviceNote>();

        // Kendi görevleri: kişisel görevler dahil
        List<WorkTask> tasks = await GetOpenTasksAsync(user.Id, start, end, cancellationToken);
        if (tasks.Count > 0)
        {
            string suggestion = managerName is null
                ? "İzinden önce bitirmeyi düşünebilirsin."
                : $"İzinden önce bitirmeyi ya da {TurkishSuffix.With(managerName)} konuşmayı düşünebilirsin.";

            notes.Add(new LeaveAdviceNote(LeaveAdviceTone.Warning,
                $"Bu tarihlerde bitmesi gereken {tasks.Count} görevin var: {DescribeTasks(tasks)}. {suggestion}"));
        }

        if (user.DepartmentId is Guid departmentId)
        {
            List<LeaveRow> team = (await GetApprovedAsync(start, end, departmentId, cancellationToken))
                .Where(l => l.UserId != user.Id)
                .ToList();

            if (team.Count > 0)
            {
                List<string> people = team.Select(l => $"{l.FirstName} {l.LastName} ({DescribeDates(l)})").ToList();
                notes.Add(new LeaveAdviceNote(LeaveAdviceTone.Info, $"Departmandan izinli olanlar: {Join(people, MaxNames, "izin")}."));
            }
        }

        return new LeaveAdviceResult(notes, null);
    }

    // ---------- ONAYLAYANA ----------

    public async Task<LeaveAdviceResult> AdviseApproverAsync(
        LeaveRequest leave, AppUser owner, string? departmentName, LeaveAdviceViewer viewer, CancellationToken cancellationToken)
    {
        List<CompanyHoliday> holidays = await holidayRepository.GetWhereAsync(h => h.Date >= leave.StartDate && h.Date <= leave.EndDate);
        List<DateOnly> workDays = FindWorkDays(leave, holidays);

        // Ayrılmış kişilerin eski izinleri sayılmasın
        IReadOnlyList<CalendarPersonRow> people = await leaveReadService.GetCalendarPeopleAsync(leave.CompanyId, null, cancellationToken);
        HashSet<Guid> otherIds = people.Where(p => p.Id != owner.Id).Select(p => p.Id).ToHashSet();
        List<LeaveRow> othersOnLeave = (await GetApprovedAsync(leave.StartDate, leave.EndDate, null, cancellationToken))
            .Where(l => otherIds.Contains(l.UserId))
            .ToList();

        var notes = new List<LeaveAdviceNote>();
        LeaveAdviceTable? table = null;

        if (leave.Status == LeaveStatus.PendingManager && owner.DepartmentId is Guid departmentId)
        {
            List<CalendarPersonRow> team = people.Where(p => p.DepartmentId == departmentId && p.Id != owner.Id).ToList();
            List<LeaveRow> teamLeaves = othersOnLeave.Where(l => l.DepartmentId == departmentId).ToList();

            AddTeamNotes(notes, team, teamLeaves, workDays, leave, viewer);
            table = BuildTable(owner, team, teamLeaves, workDays, viewer.UserId);
        }

        if (viewer.CanSeeTasks)
        {
            await AddTaskNoteAsync(notes, leave, owner, cancellationToken);
        }

        // İK adımı ya da yöneticisi olmayan departmanda yöneticinin yerine karar veren İK
        if (leave.Status == LeaveStatus.PendingHumanResources || !viewer.IsDepartmentManager)
        {
            await AddBalanceNoteAsync(notes, leave, owner);
            AddHolidayNote(notes, holidays);
            await AddOtherRequestNoteAsync(notes, leave, owner);
            AddCompanyNote(notes, othersOnLeave, workDays, owner, departmentName);
        }

        return new LeaveAdviceResult(notes, table);
    }

    private static void AddTeamNotes(
        List<LeaveAdviceNote> notes, List<CalendarPersonRow> team, List<LeaveRow> teamLeaves, List<DateOnly> workDays,
        LeaveRequest leave, LeaveAdviceViewer viewer)
    {
        HashSet<Guid> onLeaveIds = teamLeaves.Select(l => l.UserId).ToHashSet();
        List<string> names = team
            .Where(p => onLeaveIds.Contains(p.Id))
            .OrderBy(p => p.Id == viewer.UserId)   // "Elif Kaya, Mert Demir ve sen"
            .Select(p => p.Id == viewer.UserId ? "sen" : $"{p.FirstName} {p.LastName}")
            .ToList();

        notes.Add(names.Count == 0
            ? new LeaveAdviceNote(LeaveAdviceTone.Good, "Bu tarihlerde departmandan başka izinli kimse yok.")
            : new LeaveAdviceNote(LeaveAdviceTone.Info,
                $"Bu tarihlerde departmandan {names.Count} kişi daha izinli olacak: {Join(names, MaxNames, "kişi")}."));

        // Yarım gün izinde kişi günün kalanında çalışıyor: "ekipte kaç kişi kalıyor" yazılmaz
        if (leave.HalfDay is not null || workDays.Count == 0 || team.Count == 0)
        {
            return;
        }

        (DateOnly day, int remaining) = workDays
            .Select(d => (Day: d, Remaining: team.Count(p => FindDay(p.Id, d, teamLeaves) != LeaveAdviceDay.OnLeave)))
            .MinBy(d => d.Remaining);

        notes.Add(remaining == 0
            ? new LeaveAdviceNote(LeaveAdviceTone.Warning, $"{AssistantDates.On(day)} ekipte kimse kalmıyor.")
            : new LeaveAdviceNote(LeaveAdviceTone.Info, $"{AssistantDates.On(day)} ekipte {remaining} kişi kalıyor."));
    }

    private async Task AddTaskNoteAsync(List<LeaveAdviceNote> notes, LeaveRequest leave, AppUser owner, CancellationToken cancellationToken)
    {
        // Sadece toplantı görevleri: kişisel görevler kişinin kendisine özel
        List<WorkTask> tasks = (await GetOpenTasksAsync(owner.Id, leave.StartDate, leave.EndDate, cancellationToken))
            .Where(t => t.Kind == WorkTaskKind.Meeting)
            .ToList();

        string name = TurkishSuffix.Genitive(owner.FullName);
        notes.Add(tasks.Count == 0
            ? new LeaveAdviceNote(LeaveAdviceTone.Good, $"{name} bu tarihlerde bitmesi gereken toplantı görevi yok.")
            : new LeaveAdviceNote(LeaveAdviceTone.Warning,
                $"{name} bu tarihlerde bitmesi gereken {tasks.Count} görevi var: {DescribeTasks(tasks)}."));
    }

    // Bu talep henüz onaylanmadığı için kalan haktan düşülmemiştir
    private async Task AddBalanceNoteAsync(List<LeaveAdviceNote> notes, LeaveRequest leave, AppUser owner)
    {
        if (leave.Type == LeaveType.Sick)
        {
            notes.Add(new LeaveAdviceNote(LeaveAdviceTone.Info, "Hastalık izni yıllık haktan düşmez."));
            notes.Add(leave.DocumentStorageKey is null
                ? new LeaveAdviceNote(LeaveAdviceTone.Info, "Talebe rapor eklenmemiş.")
                : new LeaveAdviceNote(LeaveAdviceTone.Good, "Talebe rapor eklenmiş."));
            return;
        }

        LeaveBalanceResult balance = await balanceService.GetAsync(owner.Id, leave.CompanyId, leave.StartDate.Year);
        bool isAnnual = leave.Type == LeaveType.Annual;
        string rightName = isAnnual ? "İzin hakkı" : "Mazeret hakkı";
        decimal left = (isAnnual ? balance.Remaining : balance.ExcuseLimit - balance.ExcuseUsed) - leave.Days;

        notes.Add(left >= 0
            ? new LeaveAdviceNote(LeaveAdviceTone.Good, $"{rightName} yeterli. Onaylanırsa {LeaveTexts.FormatDays(left)} kalır.")
            : new LeaveAdviceNote(LeaveAdviceTone.Warning, $"{rightName} yetmiyor, {LeaveTexts.FormatDays(-left)} eksik."));
    }

    private static void AddHolidayNote(List<LeaveAdviceNote> notes, List<CompanyHoliday> holidays)
    {
        if (holidays.Count == 0)
        {
            notes.Add(new LeaveAdviceNote(LeaveAdviceTone.Good, "Tarihler resmî tatile denk gelmiyor."));
            return;
        }

        IEnumerable<string> days = holidays
            .OrderBy(h => h.Date)
            .Select(h => $"{AssistantDates.Range(h.Date, h.Date)} ({h.Name}{(h.IsHalfDay ? ", yarım gün" : string.Empty)})");
        notes.Add(new LeaveAdviceNote(LeaveAdviceTone.Info, $"Bu tarihlerde tatil var, izinden sayılmaz: {string.Join(", ", days)}."));
    }

    private async Task AddOtherRequestNoteAsync(List<LeaveAdviceNote> notes, LeaveRequest leave, AppUser owner)
    {
        bool hasOther = await leaveRepository.AnyAsync(l =>
            l.UserId == owner.Id
            && l.Id != leave.Id
            && l.StartDate <= leave.EndDate && l.EndDate >= leave.StartDate
            && (l.Status == LeaveStatus.Approved || l.Status == LeaveStatus.PendingManager || l.Status == LeaveStatus.PendingHumanResources));

        string name = TurkishSuffix.Genitive(owner.FullName);
        notes.Add(hasOther
            ? new LeaveAdviceNote(LeaveAdviceTone.Warning, $"{name} aynı tarihlerde başka bir talebi daha var.")
            : new LeaveAdviceNote(LeaveAdviceTone.Good, $"{name} aynı tarihlerde başka bir talebi yok."));
    }

    // En kalabalık gün: "15 Aralık'ta şirket genelinde 4 kişi izinli olacak, 1 kişi Yazılım departmanından."
    private static void AddCompanyNote(
        List<LeaveAdviceNote> notes, List<LeaveRow> othersOnLeave, List<DateOnly> workDays, AppUser owner, string? departmentName)
    {
        if (othersOnLeave.Count == 0 || workDays.Count == 0)
        {
            notes.Add(new LeaveAdviceNote(LeaveAdviceTone.Good, "Bu tarihlerde şirkette başka izinli kimse yok."));
            return;
        }

        DateOnly busiest = workDays.MaxBy(d => CountOnLeave(othersOnLeave, d));
        List<LeaveRow> thatDay = othersOnLeave.Where(l => l.StartDate <= busiest && l.EndDate >= busiest).ToList();

        // Talep sahibi de sayılır
        string text = $"{AssistantDates.On(busiest)} şirket genelinde {CountOnLeave(thatDay, busiest) + 1} kişi izinli olacak";
        if (departmentName is not null)
        {
            int fromDepartment = CountOnLeave(thatDay.Where(l => l.DepartmentId == owner.DepartmentId), busiest) + 1;
            text += $", {fromDepartment} kişi {departmentName} departmanından";
        }

        notes.Add(new LeaveAdviceNote(LeaveAdviceTone.Info, $"{text}."));
    }

    // ---------- TABLO ----------

    private static LeaveAdviceTable BuildTable(
        AppUser owner, List<CalendarPersonRow> team, List<LeaveRow> teamLeaves, List<DateOnly> workDays, Guid viewerId)
    {
        List<DateOnly> days = workDays.Take(MaxTableDays).ToList();
        var rows = new List<LeaveAdviceRow>
        {
            new(owner.Id, owner.FullName, true, false, days.Select(_ => LeaveAdviceDay.Requested).ToList())
        };

        rows.AddRange(team
            .Select(p => new LeaveAdviceRow(
                p.Id, $"{p.FirstName} {p.LastName}", false, p.Id == viewerId, days.Select(d => FindDay(p.Id, d, teamLeaves)).ToList()))
            .OrderBy(r => r.Days.All(d => d == LeaveAdviceDay.Working)));   // İzinliler üstte, ad sırası korunur

        return new LeaveAdviceTable(days, workDays.Count > days.Count, rows);
    }

    private static LeaveAdviceDay FindDay(Guid userId, DateOnly day, List<LeaveRow> leaves)
    {
        List<LeaveRow> thatDay = leaves.Where(l => l.UserId == userId && l.StartDate <= day && l.EndDate >= day).ToList();
        if (thatDay.Count == 0)
        {
            return LeaveAdviceDay.Working;
        }

        // Sabah ve öğleden sonra ayrı ayrı izinliyse tam gün
        return thatDay.Count == 1 && thatDay[0].HalfDay is not null ? LeaveAdviceDay.HalfDay : LeaveAdviceDay.OnLeave;
    }

    // ---------- ORTAK ----------

    private async Task<IReadOnlyList<LeaveRow>> GetApprovedAsync(
        DateOnly start, DateOnly end, Guid? departmentId, CancellationToken cancellationToken)
    {
        return await leaveReadService.GetLeavesAsync([LeaveStatus.Approved], start, end, departmentId, cancellationToken);
    }

    private async Task<List<WorkTask>> GetOpenTasksAsync(Guid userId, DateOnly start, DateOnly end, CancellationToken cancellationToken)
    {
        return (await taskReadService.GetUserTasksDueBetweenAsync(userId, start, end, cancellationToken))
            .Where(t => t.Status == WorkTaskStatus.ToDo)
            .ToList();
    }

    // Hafta sonu ve tam gün tatil hariç (izin gün hesabıyla aynı kural)
    private static List<DateOnly> FindWorkDays(LeaveRequest leave, List<CompanyHoliday> holidays)
    {
        Dictionary<DateOnly, CompanyHoliday> byDate = holidays.ToDictionary(h => h.Date);
        var days = new List<DateOnly>();

        for (DateOnly day = leave.StartDate; day <= leave.EndDate; day = day.AddDays(1))
        {
            if (LeaveDayCalculator.GetWorkValue(day, byDate) > 0)
            {
                days.Add(day);
            }
        }

        return days;
    }

    private static int CountOnLeave(IEnumerable<LeaveRow> leaves, DateOnly day)
    {
        return leaves.Where(l => l.StartDate <= day && l.EndDate >= day).Select(l => l.UserId).Distinct().Count();
    }

    // "“Bildirim servisi” (22 Aralık), “Sürüm testleri” (23 Aralık) ve 2 görev daha"
    private static string DescribeTasks(List<WorkTask> tasks)
    {
        List<string> items = tasks.Select(t => $"“{t.Title}” ({AssistantDates.Range(t.DueDate, t.DueDate)})").ToList();
        return Join(items, MaxTasks, "görev");
    }

    private static string DescribeDates(LeaveRow leave)
    {
        string dates = AssistantDates.Range(leave.StartDate, leave.EndDate);
        return leave.HalfDay is null ? dates : $"{dates}, yarım gün";
    }

    // "A", "A ve B", "A, B ve C"; sınırı aşarsa "A, B, C ve 4 kişi daha"
    private static string Join(List<string> items, int limit, string itemName)
    {
        if (items.Count > limit)
        {
            return $"{string.Join(", ", items.Take(limit))} ve {items.Count - limit} {itemName} daha";
        }

        return items.Count == 1 ? items[0] : $"{string.Join(", ", items.SkipLast(1))} ve {items[^1]}";
    }
}