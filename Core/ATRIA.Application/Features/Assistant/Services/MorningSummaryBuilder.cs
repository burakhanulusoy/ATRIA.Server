using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Contracts.Persistence.Models;
using ATRIA.Application.Features.Assistant.Helpers;
using ATRIA.Application.Features.Assistant.Models;
using ATRIA.Application.Features.Leaves.Services;
using ATRIA.Application.Features.WorkTasks.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Assistant.Services;

// Bir şirketin sabah özetlerini hazırlar. Şirketin verisi BİR KEZ okunur, kişilere bellekte dağıtılır.
// Şirket kapsamında çalışır (IBackgroundCompanyScope): sorgular sadece bu şirketi görür.
//
// Özet kime gider? Yapacak bir şeyi olana: biten ya da geciken görevi, onayında bekleyen işi ya da (İK) biten belge.
// "Onay bekleyen görevin" ve "bugün izinliler" bilgi satırıdır; tek başlarına özet göndermez.
public class MorningSummaryBuilder(
    IMorningSummaryStore store,
    IWorkTaskReadService taskReadService,
    ILeaveReadService leaveReadService,
    IReportReadService reportReadService,
    TaskApproverResolver taskApproverResolver,
    LeaveApproverResolver leaveApproverResolver)
{
    private const int MaxTasks = 10;
    private const int MaxDocuments = 5;
    private const int DocumentDaysAhead = 30;

    private static readonly LeaveStatus[] PendingStatuses = [LeaveStatus.PendingManager, LeaveStatus.PendingHumanResources];

    // Bugün iş günü değilse boş liste
    public async Task<IReadOnlyList<MorningSummary>> BuildAsync(Company company, DateOnly today, CancellationToken cancellationToken)
    {
        var calendar = new ReminderCalendar(company, today, await reportReadService.GetHolidaysBetweenAsync(
            company.Id, today.AddDays(-ReminderCalendar.DaysBack), today.AddDays(ReminderCalendar.DaysAhead), cancellationToken));

        if (!calendar.IsWorkDay(today))
        {
            return [];
        }

        CompanyMorning morning = await LoadAsync(company, calendar, cancellationToken);
        var summaries = new List<MorningSummary>();

        foreach (MorningRecipientRow person in morning.People)
        {
            if (PeopleOnLeave.IsAwayInTheMorning(morning.LeavesToday[person.UserId]))
            {
                continue;
            }

            AssistantContent? content = BuildFor(person, morning);
            if (content is not null)
            {
                summaries.Add(new MorningSummary(person.UserId, content));
            }
        }

        return summaries;
    }

    private async Task<CompanyMorning> LoadAsync(Company company, ReminderCalendar calendar, CancellationToken cancellationToken)
    {
        DateOnly today = calendar.Today;
        IReadOnlyList<MorningRecipientRow> people = await store.GetRecipientsAsync(company.Id, cancellationToken);
        ILookup<Guid, LeaveRow> leavesToday = (await leaveReadService.GetLeavesAsync(
            [LeaveStatus.Approved], today, today, departmentId: null, cancellationToken)).ToLookup(l => l.UserId);

        // Uzun tatilden önce 3 günden uzağı da gerekebilir
        DateOnly lastDueDate = calendar.NextWorkDay() > today.AddDays(3) ? calendar.NextWorkDay() : today.AddDays(3);
        IReadOnlyList<WorkTask> tasks = await taskReadService.GetToDoTasksDueBetweenAsync(
            company.Id, DateOnly.MinValue, lastDueDate, cancellationToken);

        IReadOnlyList<TaskApprovalRow> waitingTasks = await taskReadService.GetAwaitingApprovalTasksAsync(cancellationToken);
        TaskApproverDirectory taskApprovers = await taskApproverResolver.LoadAsync(
            company.Id, waitingTasks.Select(t => t.AssignedById), cancellationToken);

        IReadOnlyList<LeaveRow> waitingLeaves = await leaveReadService.GetLeavesAsync(PendingStatuses, null, null, null, cancellationToken);
        LeaveApproverDirectory leaveApprovers = await leaveApproverResolver.LoadAsync(company.Id);

        // Hangisinin bugün yazılacağına takvim karar verir
        IReadOnlyList<ExpiringDocumentRow> documents = await store.GetExpiringDocumentsAsync(
            company.Id, today.AddDays(DocumentDaysAhead), cancellationToken);

        return new CompanyMorning(
            calendar,
            people,
            leavesToday,
            tasks.ToLookup(t => t.AssigneeId),
            waitingTasks
                .Select(t => new WaitingTask(t.AssigneeId, taskApprovers.GetApproversForWaitingTask(t.AssigneeId, t.AssigneeDepartmentId, t.AssignedById)))
                .ToList(),
            waitingLeaves
                .SelectMany(l => leaveApprovers.GetApprovers(l.Status, l.UserId, l.DepartmentId))
                .ToLookup(approver => approver.Id),
            documents.Select(d => MorningSummaryTexts.ForDocument(d, calendar)).OfType<AssistantLine>().ToList(),
            FindDocumentRecipients(people, leavesToday));
    }

    // Belge hatırlatması İK'ya gider. Şirkette İK yoksa ya da bugün hepsi izinliyse müdüre: hatırlatma kaybolmasın.
    private static IReadOnlySet<Guid> FindDocumentRecipients(IReadOnlyList<MorningRecipientRow> people, ILookup<Guid, LeaveRow> leavesToday)
    {
        HashSet<Guid> humanResources = people
            .Where(p => p.IsHumanResources && !PeopleOnLeave.IsAwayInTheMorning(leavesToday[p.UserId]))
            .Select(p => p.UserId)
            .ToHashSet();

        return humanResources.Count > 0 ? humanResources : people.Where(p => p.IsManager).Select(p => p.UserId).ToHashSet();
    }

    // Söyleyecek bir şey yoksa null
    private static AssistantContent? BuildFor(MorningRecipientRow person, CompanyMorning morning)
    {
        var lines = new List<AssistantLine>();

        int approvalTasks = morning.WaitingTasks.Count(t => t.ApproverIds.Contains(person.UserId));
        int approvalLeaves = morning.LeaveApprovals[person.UserId].Count();
        if (approvalTasks + approvalLeaves > 0)
        {
            lines.Add(MorningSummaryTexts.WaitingForApproval(approvalTasks, approvalLeaves));
        }

        if (morning.DocumentRecipientIds.Contains(person.UserId))
        {
            AddLimited(lines, morning.DocumentLines, MaxDocuments, "belge");
        }

        List<AssistantLine> taskLines = morning.TasksByPerson[person.UserId]
            .Select(t => MorningSummaryTexts.ForTask(t, morning.Calendar))
            .OfType<AssistantLine>()
            .ToList();
        AddLimited(lines, taskLines, MaxTasks, "görev");

        if (lines.Count == 0)
        {
            return null;
        }

        AddOwnWaitingTasks(lines, person, morning);
        AddPeopleOnLeave(lines, person, morning);

        return new AssistantContent(MorningSummaryTexts.Title(person.FirstName), Lines: lines,
            Action: ChooseAction(approvalTasks, approvalLeaves, taskLines.Count));
    }

    private static void AddLimited(List<AssistantLine> lines, IReadOnlyList<AssistantLine> items, int limit, string itemName)
    {
        lines.AddRange(items.Take(limit));
        if (items.Count > limit)
        {
            lines.Add(new AssistantLine($"ve {items.Count - limit} {itemName} daha"));
        }
    }

    private static void AddOwnWaitingTasks(List<AssistantLine> lines, MorningRecipientRow person, CompanyMorning morning)
    {
        List<WaitingTask> own = morning.WaitingTasks.Where(t => t.AssigneeId == person.UserId).ToList();
        if (own.Count == 0)
        {
            return;
        }

        List<Guid> approverIds = own.SelectMany(t => t.ApproverIds).Distinct().ToList();
        string? approverName = approverIds.Count == 1
            ? morning.People.FirstOrDefault(p => p.UserId == approverIds[0])?.FullName
            : null;

        lines.Add(MorningSummaryTexts.OwnTasksAwaitingApproval(own.Count, approverName));
    }

    // İK ve müdür bütün şirketi, diğerleri kendi departmanını görür ("Bugün kim izinli?" ile aynı kural)
    private static void AddPeopleOnLeave(List<AssistantLine> lines, MorningRecipientRow person, CompanyMorning morning)
    {
        bool seesCompany = person.IsManager || person.IsHumanResources;

        List<string> names = morning.People
            .Where(p => p.UserId != person.UserId
                        && morning.LeavesToday.Contains(p.UserId)
                        && (seesCompany || (person.DepartmentId is not null && p.DepartmentId == person.DepartmentId)))
            .Select(p => PeopleOnLeave.Describe(p.FullName, morning.LeavesToday[p.UserId]))
            .ToList();

        if (names.Count > 0)
        {
            lines.Add(MorningSummaryTexts.OnLeaveToday(names));
        }
    }

    // Tek düğme: önce başkasını bekleten iş, sonra kendi görevleri. Sadece belge varsa Kişiler.
    private static AssistantAction ChooseAction(int approvalTasks, int approvalLeaves, int taskCount)
    {
        if (approvalTasks > 0)
        {
            return new AssistantAction(AssistantActionKind.OpenTaskApprovals, "Onaylara git");
        }

        if (approvalLeaves > 0)
        {
            return new AssistantAction(AssistantActionKind.OpenLeaveApprovals, "İzin onaylarına git");
        }

        return taskCount > 0
            ? new AssistantAction(AssistantActionKind.OpenMyTasks, "Görevlerime git")
            : new AssistantAction(AssistantActionKind.OpenPeople, "Kişilere git");
    }

    private record WaitingTask(Guid AssigneeId, IReadOnlyList<Guid> ApproverIds);

    // Şirketin bu sabahki verisi
    private record CompanyMorning(
        ReminderCalendar Calendar,
        IReadOnlyList<MorningRecipientRow> People,
        ILookup<Guid, LeaveRow> LeavesToday,
        ILookup<Guid, WorkTask> TasksByPerson,
        IReadOnlyList<WaitingTask> WaitingTasks,
        ILookup<Guid, UserContactRow> LeaveApprovals,          // Onaylayıcı -> onu bekleyen her izin için bir satır
        IReadOnlyList<AssistantLine> DocumentLines,
        IReadOnlySet<Guid> DocumentRecipientIds);
}