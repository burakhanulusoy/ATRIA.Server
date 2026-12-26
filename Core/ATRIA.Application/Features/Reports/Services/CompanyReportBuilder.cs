using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Office.Helpers;
using ATRIA.Application.Features.Office.Services;
using ATRIA.Application.Features.Reports.Helpers;
using ATRIA.Application.Features.Reports.Results;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Reports.Services;

// Şirket raporu. Kararlar: proje notları, "Şirket raporu kararları (16 Aralık 2026, 4. adım)".
// Kişilerin günleri Raporum ile AYNI hesap (ActivityPeriodLoader); kapsamdaki herkes tek seferde yüklenir.
public class CompanyReportBuilder(
    ActivityPeriodLoader periodLoader,
    IReportReadService reportReadService,
    IPresenceStore presenceStore,
    PresenceService presenceService)
{
    private const int OccupancyDays = 28;   // Ofis doluluğu: son 4 hafta

    // requestedTo: istenen bitiş (bugünden sonra olabilir). Rakamlar bugüne kadar; izin günleri dönemin tamamına göre.
    public async Task<CompanyReportResult> BuildAsync(
        Company company, CompanyReportScope scope, DateOnly from, DateOnly requestedTo, CancellationToken cancellationToken = default)
    {
        DateOnly today = AppTimeZone.TodayInTurkey();
        DateTime nowUtc = DateTime.UtcNow;
        DateOnly to = requestedTo > today ? today : requestedTo;

        IReadOnlyList<ReportScopePerson> people = await reportReadService.GetReportPeopleAsync(company.Id, scope.DepartmentIds, cancellationToken: cancellationToken);
        List<Guid> userIds = people.Select(p => p.UserId).ToList();

        ActivityPeriod period = await periodLoader.LoadAsync(company, userIds, from, to, cancellationToken);
        Dictionary<Guid, PersonPeriod> persons = userIds.ToDictionary(id => id, period.ForUser);
        IReadOnlyDictionary<Guid, ReportLeaveDaysResult> leaveDays = await periodLoader.CountLeaveDaysAsync(company, userIds, from, requestedTo, cancellationToken);

        // Toplantıların kendi süresi ve katılan sayısı (kapasite kartı bütün şirketin toplantılarına bakar)
        IReadOnlyList<MeetingStatsRow> meetingStats = await reportReadService.GetMeetingStatsBetweenAsync(
            company.Id, AppTimeZone.TurkeyDayStartUtc(from), AppTimeZone.TurkeyDayStartUtc(to.AddDays(1)), nowUtc, cancellationToken);
        Dictionary<Guid, MeetingStatsRow> statsById = meetingStats.ToDictionary(m => m.MeetingId);

        // Seçili departmanlar (karşılaştırma tablosu)
        List<ReportDepartmentRow> shownDepartments = scope.SelectedDepartmentId is Guid selectedId
            ? scope.AllowedDepartments.Where(d => d.Id == selectedId).ToList()
            : scope.AllowedDepartments.ToList();

        return new CompanyReportResult
        {
            From = from,
            To = to,
            IncludesToday = to == today,
            WorkStartTime = company.WorkStartTime,
            WorkEndTime = company.WorkEndTime,
            LunchStartTime = company.LunchStartTime,
            LunchEndTime = company.LunchEndTime,
            DepartmentId = scope.SelectedDepartmentId,
            CanChooseDepartment = scope.IsCompanyManager,
            DepartmentOptions = scope.AllowedDepartments
                .Select(d => new ReportDepartmentOptionResult { Id = d.Id, Name = d.Name })
                .ToList(),
            PeopleCount = people.Count,
            DepartmentCount = shownDepartments.Count,
            Cards = await BuildCardsAsync(company, people, persons, leaveDays, statsById, today, cancellationToken),
            Departments = shownDepartments
                .Select(department => BuildDepartment(department, people, persons, leaveDays))
                .ToList(),
            OfficeNow = await BuildOfficeNowAsync(company, people, cancellationToken),
            PendingLeaves = await BuildPendingLeavesAsync(company, userIds, cancellationToken),
            Occupancy = await BuildOccupancyAsync(company, userIds, today, cancellationToken),
            Capacity = scope.IsCompanyManager ? BuildCapacity(company, meetingStats) : null
        };
    }

    private async Task<CompanyReportCardsResult> BuildCardsAsync(
        Company company,
        IReadOnlyList<ReportScopePerson> people,
        Dictionary<Guid, PersonPeriod> persons,
        IReadOnlyDictionary<Guid, ReportLeaveDaysResult> leaveDays,
        Dictionary<Guid, MeetingStatsRow> statsById,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        // Kişi başına, günde: bütün kişilerin günleri birlikte (Raporum'daki ortalamayla aynı hesap)
        ReportTotalsResult totals = PersonalReportBuilder.BuildTotals(persons.Values.SelectMany(p => p.Days.Select(d => d.Result)));

        // Toplantılar: kapsamdan en az bir kişinin mesai içinde katıldığı; süre toplantının kendi süresi
        HashSet<Guid> meetingIds = persons.Values.SelectMany(p => p.CountedMeetings.Select(m => m.SourceId)).ToHashSet();
        int meetingSeconds = meetingIds
            .Where(statsById.ContainsKey)
            .Sum(id => (int)Math.Round((statsById[id].EndAt - statsById[id].StartedAt).TotalSeconds));

        // Bugün izinli (tam ya da yarım gün); izin türü gösterilmez (KVKK)
        IReadOnlyList<UserLeaveDay> leavesToday = await reportReadService.GetApprovedLeavesAsync(
            company.Id, people.Select(p => p.UserId).ToList(), today, cancellationToken);
        HashSet<Guid> onLeaveIds = leavesToday.Select(l => l.UserId).ToHashSet();

        return new CompanyReportCardsResult
        {
            AverageActiveSeconds = totals.AverageActiveSeconds,
            AverageOnlineSeconds = totals.AverageOnlineSeconds,
            AverageAwaySeconds = totals.AverageAwaySeconds,
            MeetingCount = meetingIds.Count,
            MeetingSeconds = meetingSeconds,
            OnLeaveToday = people.Where(p => onLeaveIds.Contains(p.UserId)).Select(p => p.FullName).ToList(),
            LeaveDays = leaveDays.Values.Sum(l => l.Total)
        };
    }

    // Departmanın kişi başına günlük ortalamaları: üyelerin toplam süresi / çalışmaları gereken gün toplamı
    // (tamamlanmış günler; izin, tatil ve kayıt yok günleri hariç)
    private static DepartmentComparisonResult BuildDepartment(
        ReportDepartmentRow department,
        IReadOnlyList<ReportScopePerson> people,
        Dictionary<Guid, PersonPeriod> persons,
        IReadOnlyDictionary<Guid, ReportLeaveDaysResult> leaveDays)
    {
        List<Guid> memberIds = people.Where(p => p.DepartmentId == department.Id).Select(p => p.UserId).ToList();
        List<ReportDayResult> completedDays = memberIds
            .SelectMany(id => persons[id].CountedDays.Select(d => d.Result))
            .Where(d => !d.IsToday)
            .ToList();
        decimal weight = completedDays.Sum(d => ActivityPeriod.WeightOf(d.Kind));

        int? Average(Func<ReportDayResult, int> selector)
        {

            return weight > 0 ? (int)Math.Round(completedDays.Sum(d => (long)selector(d)) / weight) : null;

        }

        return new DepartmentComparisonResult
        {
            DepartmentId = department.Id,
            Name = department.Name,
            ManagerName = department.ManagerName,
            PeopleCount = memberIds.Count,
            AverageOnlineSeconds = Average(d => d.OnlineSeconds),
            AverageActiveSeconds = Average(d => d.ActiveSeconds),
            AveragePureActiveSeconds = Average(d => Math.Max(0, d.ActiveSeconds - d.MeetingSeconds - d.CallSeconds)),
            AverageMeetingSeconds = Average(d => d.MeetingSeconds),
            AverageCallSeconds = Average(d => d.CallSeconds),
            AverageAwaySeconds = Average(d => d.AwaySeconds),
            MeetingCount = memberIds.SelectMany(id => persons[id].CountedMeetings.Select(m => m.SourceId)).Distinct().Count(),
            LeaveDays = memberIds.Sum(id => leaveDays[id].Total)
        };
    }

    // Şu an ofiste: ofis ekranıyla aynı kural (PresenceRules)
    private async Task<OfficeNowResult> BuildOfficeNowAsync(
        Company company, IReadOnlyList<ReportScopePerson> people, CancellationToken cancellationToken)
    {
        List<Guid> userIds = people.Select(p => p.UserId).ToList();
        IReadOnlyDictionary<Guid, bool> online = await presenceStore.GetOnlineUsersAsync(company.Id);
        IReadOnlySet<Guid> onLeave = await presenceService.GetUsersOnLeaveTodayAsync(company.Id, userIds, cancellationToken);
        IReadOnlySet<Guid> inMeeting = await presenceService.GetUsersInMeetingAsync(company.Id, userIds, cancellationToken);
        IReadOnlySet<Guid> inCall = await presenceService.GetUsersInCallAsync(company.Id, userIds, cancellationToken);

        List<PresenceStatus> statuses = people
            .Select(p =>
            {
                bool isOnline = online.TryGetValue(p.UserId, out bool isAway);
                return PresenceRules.GetEffectiveStatus(
                    onLeave.Contains(p.UserId), isOnline, inMeeting.Contains(p.UserId), inCall.Contains(p.UserId), isAway, p.ChosenStatus);
            })
            .ToList();

        return new OfficeNowResult
        {
            PeopleCount = people.Count,
            Counts = statuses
                .GroupBy(s => s)
                .OrderBy(g => g.Key)
                .Select(g => new PresenceCountResult { Status = g.Key, Count = g.Count() })
                .ToList()
        };
    }

    private async Task<PendingLeavesResult> BuildPendingLeavesAsync(Company company, List<Guid> userIds, CancellationToken cancellationToken)
    {
        PendingLeaveCounts counts = await reportReadService.GetPendingLeaveCountsAsync(company.Id, userIds, cancellationToken);
        return new PendingLeavesResult
        {
            Total = counts.PendingManager + counts.PendingHumanResources,
            AtManagers = counts.PendingManager,
            AtHumanResources = counts.PendingHumanResources
        };
    }

    // Ofis doluluğu: son 4 haftanın tamamlanmış iş günleri, gün x saat.
    // Oran = çevrimiçi dakika / o saatte çalışması gereken dakika (izinli, tatil ve öğle arası paydaya girmez).
    private async Task<OccupancyResult> BuildOccupancyAsync(
        Company company, List<Guid> userIds, DateOnly today, CancellationToken cancellationToken)
    {
        DateOnly from = today.AddDays(-OccupancyDays);
        DateOnly to = today.AddDays(-1);
        var result = new OccupancyResult { From = from, To = to };

        if (userIds.Count == 0)
        {
            return result;
        }

        ActivityPeriod period = await periodLoader.LoadAsync(company, userIds, from, to, cancellationToken);
        var cells = new Dictionary<(DayOfWeek Day, int Hour), OccupancyAccumulator>();

        foreach (Guid userId in userIds)
        {
            foreach (PersonDay day in period.ForUser(userId).CountedDays)
            {
                int[] expected = HourlyActivity.ExpectedMinutesByHour(day.WorkDay);
                for (int hour = 0; hour < 24; hour++)
                {
                    if (expected[hour] == 0)
                    {
                        continue;
                    }

                    var key = (day.Result.Date.DayOfWeek, hour);
                    if (!cells.TryGetValue(key, out OccupancyAccumulator? cell))
                    {
                        cell = new OccupancyAccumulator();
                        cells[key] = cell;
                    }

                    cell.ExpectedMinutes += expected[hour];
                    cell.OnlineMinutes += Math.Min(day.HourlyOnlineMinutes[hour], expected[hour]);
                    cell.Dates.Add(day.Result.Date);
                }
            }
        }

        result.Cells = cells
            .OrderBy(pair => ((int)pair.Key.Day + 6) % 7)   // Pazartesi önce
            .ThenBy(pair => pair.Key.Hour)
            .Select(pair => new OccupancyCellResult
            {
                DayOfWeek = pair.Key.Day,
                Hour = pair.Key.Hour,
                Ratio = Math.Round((decimal)pair.Value.OnlineMinutes / pair.Value.ExpectedMinutes, 3),
                AverageOnlinePeople = Math.Round((decimal)pair.Value.OnlineMinutes / 60 / pair.Value.Dates.Count, 1),
                AverageExpectedPeople = Math.Round((decimal)pair.Value.ExpectedMinutes / 60 / pair.Value.Dates.Count, 1)
            })
            .ToList();

        result.Busiest = result.Cells.OrderByDescending(c => c.Ratio).FirstOrDefault();
        result.Emptiest = result.Cells.OrderBy(c => c.Ratio).FirstOrDefault();
        return result;
    }

    // Toplantı kapasitesi (sadece müdür): dönemin en kalabalık toplantısı ve kendi sınırına dayanan toplantılar
    private static MeetingCapacityResult BuildCapacity(Company company, IReadOnlyList<MeetingStatsRow> meetings)
    {
        MeetingStatsRow? largest = meetings.OrderByDescending(m => m.AttendedCount).FirstOrDefault();

        return new MeetingCapacityResult
        {
            Capacity = company.MeetingCapacity,
            LargestMeetingAttended = largest?.AttendedCount ?? 0,
            LargestMeetingTitle = largest?.Title,
            MeetingsAtCapacity = meetings.Count(m => m.Capacity > 0 && m.AttendedCount >= m.Capacity)
        };
    }
    // ---------- EXCEL (kişi bazında) ----------
    // Kişilerin günleri ekrandaki rakamlarla AYNI hesap. Müdürün dosyasında dönemde kaydı olan kapatılmış hesaplar da
    // ("Ayrıldı"); departman yöneticisinde sadece açık hesaplar. İzin günü sadece toplam (türler gizli).
    public async Task<CompanyReportExportRows> BuildExportRowsAsync(
        Company company, CompanyReportScope scope, DateOnly from, DateOnly requestedTo, CancellationToken cancellationToken = default)
    {
        DateOnly today = AppTimeZone.TodayInTurkey();
        DateOnly to = requestedTo > today ? today : requestedTo;

        IReadOnlyList<ReportScopePerson> scopePeople = await reportReadService.GetReportPeopleAsync(
            company.Id, scope.DepartmentIds, includeClosed: scope.IsCompanyManager, cancellationToken);
        List<Guid> scopeIds = scopePeople.Select(p => p.UserId).ToList();

        ActivityPeriod period = await periodLoader.LoadAsync(company, scopeIds, from, to, cancellationToken);
        Dictionary<Guid, PersonPeriod> persons = scopeIds.ToDictionary(id => id, period.ForUser);

        // Kapatılmış hesap: sadece dönemde kaydı varsa (en az bir günde çevrimiçi süre)
        List<ReportScopePerson> people = scopePeople
            .Where(p => p.Status != AccountStatus.Closed || persons[p.UserId].CountedDays.Any(d => d.Result.OnlineSeconds > 0))
            .ToList();
        List<Guid> userIds = people.Select(p => p.UserId).ToList();

        IReadOnlyDictionary<Guid, ReportLeaveDaysResult> leaveDays = await periodLoader.CountLeaveDaysAsync(company, userIds, from, requestedTo, cancellationToken);

        // Görevler: Raporum'daki kurallarla aynı (tamamlanma dönem içinde, zamanında = bitiş gününden sonra değil)
        DateTime fromUtc = AppTimeZone.TurkeyDayStartUtc(from);
        DateTime toUtc = AppTimeZone.TurkeyDayStartUtc(requestedTo.AddDays(1));
        ILookup<Guid, ReportPersonTaskRow> tasks = (await reportReadService.GetTaskRowsForPeopleAsync(
            company.Id, userIds, fromUtc, toUtc, today, cancellationToken)).ToLookup(t => t.UserId);

        var personRows = new List<CompanyReportPersonExcelRow>();
        var dayRows = new List<CompanyReportDayExcelRow>();

        foreach (ReportScopePerson person in people)
        {
            PersonPeriod personPeriod = persons[person.UserId];
            ReportTotalsResult totals = PersonalReportBuilder.BuildTotals(personPeriod.Days.Select(d => d.Result));

            List<ReportPersonTaskRow> completed = tasks[person.UserId]
                .Where(t => t.Status == WorkTaskStatus.Done && t.CompletedAt is not null)
                .ToList();
            int onTime = completed.Count(t => DateOnly.FromDateTime(AppTimeZone.ToTurkeyTime(t.CompletedAt!.Value)) <= t.DueDate);

            personRows.Add(new CompanyReportPersonExcelRow(
                person.FullName,
                person.DepartmentName,
                person.Title,
                person.Status == AccountStatus.Closed,
                totals.ExpectedWorkDays,
                totals.PlannedWorkSeconds,
                totals.OnlineSeconds,
                totals.ActiveSeconds,
                totals.MeetingSeconds,
                totals.CallSeconds,
                totals.AwaySeconds,
                totals.AverageActiveSeconds,
                personPeriod.CountedMeetings.Count,
                personPeriod.CountedCallIds.Count,
                leaveDays[person.UserId].Total,
                completed.Count,
                onTime,
                completed.Count - onTime,
                tasks[person.UserId].Count(t => t.Status == WorkTaskStatus.ToDo && t.DueDate < today)));

            foreach (PersonDay day in personPeriod.CountedDays)
            {
                ReportDayResult result = day.Result;
                dayRows.Add(new CompanyReportDayExcelRow(
                    person.FullName,
                    person.DepartmentName,
                    result.Date,
                    DayKindName(result),
                    result.PlannedWorkSeconds,
                    result.OnlineSeconds,
                    result.ActiveSeconds,
                    result.MeetingSeconds,
                    result.CallSeconds,
                    result.AwaySeconds,
                    TurkeyTimeOf(result.FirstOnlineAt),
                    TurkeyTimeOf(result.LastOnlineAt)));
            }
        }

        // Günlük döküm: tarihe, sonra ada göre
        dayRows = dayRows.OrderBy(d => d.Date).ThenBy(d => d.FullName).ToList();
        return new CompanyReportExportRows(personRows, dayRows);
    }

    private static string DayKindName(ReportDayResult day)
    {
        string name = day.Kind switch
        {
            ReportDayKind.HalfDayHoliday => "Arife",
            ReportDayKind.HalfDayLeave => "Yarım gün izin",
            _ => "İş günü"
        };

        return day.IsToday ? $"{name} (sürüyor)" : name;
    }

    private static TimeOnly? TurkeyTimeOf(DateTime? utc)
    {
        return utc is DateTime value ? TimeOnly.FromDateTime(AppTimeZone.ToTurkeyTime(value)) : null;
    }


    private sealed class OccupancyAccumulator
    {
        public int OnlineMinutes { get; set; }
        public int ExpectedMinutes { get; set; }
        public HashSet<DateOnly> Dates { get; } = [];
    }
}


// Excel'in satırları (kişiler ve günlük döküm)
public record CompanyReportExportRows(
    IReadOnlyList<CompanyReportPersonExcelRow> People,
    IReadOnlyList<CompanyReportDayExcelRow> Days);

// Raporun kapsamı (handler yetkiye göre belirler).
// DepartmentIds: kişiler; boşsa bütün şirket (departmanı olmayanlar dahil). AllowedDepartments: süzgeçte seçilebilenler.
public record CompanyReportScope(
    IReadOnlyCollection<Guid>? DepartmentIds,
    Guid? SelectedDepartmentId,
    IReadOnlyList<ReportDepartmentRow> AllowedDepartments,
    bool IsCompanyManager);