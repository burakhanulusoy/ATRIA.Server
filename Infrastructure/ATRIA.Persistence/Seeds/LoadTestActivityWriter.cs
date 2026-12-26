using ATRIA.Application.Contracts.Persistence;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace ATRIA.Persistence.Seeds;

// SADECE GELİŞTİRME: yük testinin iş verisi (LoadTestDataService çağırır): izinler, görevler, toplantılar, görüşmeler,
// bildirimler, işlem kaydı ve rapor özetleri.
//
// Neden düz SQL? Satırları veritabanı kendi içinde üretir (INSERT ... SELECT ... generate_series), API'den hiçbir satır gitmez.
// generate_series(1, 60): 1'den 60'a kadar satır üretir; kişilerle çarpılınca herkese 60 satır düşer.
// Şirketler "Yük testi" sektöründen tanınır, ABC Yazılım'a dokunulmaz.
public class LoadTestActivityWriter(AppDbContext context, ILogger<LoadTestActivityWriter> logger)
{
    // Çağıran bir işlem (transaction) açmış olmalı: geçici tablolar işlem bitince kendiliğinden silinir
    public async Task<List<LoadTestTableResult>> WriteAsync(CancellationToken cancellationToken)
    {
        await context.Database.ExecuteSqlRawAsync(Preparation, cancellationToken);

        var results = new List<LoadTestTableResult>();
        foreach (var (table, sql) in Tables)
        {
            var stopwatch = Stopwatch.StartNew();
            int rows = await context.Database.ExecuteSqlRawAsync(sql, cancellationToken);
            results.Add(new LoadTestTableResult(table, rows));
            logger.LogInformation("Yük testi: {Table}, {Rows} satır, {Seconds} sn", table, rows, (int)stopwatch.Elapsed.TotalSeconds);
        }

        return results;
    }

    // Sıra önemli: katılımcılar ve görevler toplantılara, geçmişler izinlere ve görevlere bağlı
    private static readonly (string Table, string Sql)[] Tables =
    [
        ("LeaveRequests", LeaveRequests),
        ("LeaveRequestHistories", LeaveRequestHistories),
        ("Meetings", Meetings),
        ("MeetingParticipants", MeetingParticipants),
        ("WorkTasks (toplantı)", MeetingTasks),
        ("WorkTaskHistories", MeetingTaskHistories),
        ("WorkTasks (kişisel)", PersonalTasks),
        ("Calls", Calls),
        ("Notifications", Notifications),
        ("AuditLogs", AuditLogs),
        ("ActivityDailySummaries", DailySummaries),
        ("ActivityEvents", ActivityEvents)
    ];

    // ---------- HAZIRLIK ----------

    // time_id: verilen ana göre sıralı kimlik (uygulamadaki Guid v7 gibi). Rastgele kimlik indeksleri olduğundan yavaş gösterirdi.
    // load_people: sahte kişiler; adı, rolü, departman içindeki sırası, yöneticisi ve şirketin İK'sı yanında hazır.
    // load_days: son 2 yılın iş günleri, bugün hariç.
    // Kişiler ve şirketler 2 yıl önce açılmış görünsün, raporlar eski günleri de saysın.
    private const string Preparation = """
        SELECT setseed(0.4821);

        CREATE OR REPLACE FUNCTION pg_temp.time_id(at_time timestamptz) RETURNS uuid LANGUAGE sql VOLATILE AS $$
            SELECT (lpad(to_hex((extract(epoch FROM at_time) * 1000)::bigint), 12, '0')
                    || '7' || substr(noise, 1, 3) || '8' || substr(noise, 4, 15))::uuid
            FROM (SELECT md5(random()::text) AS noise) AS source
        $$;

        CREATE TEMP TABLE load_people ON COMMIT DROP AS
        SELECT u."Id" AS id, u."CompanyId" AS company_id, u."DepartmentId" AS department_id,
               u."FirstName" || ' ' || u."LastName" AS name, r."Name" AS role,
               d."ManagerId" AS manager_id, manager."FirstName" || ' ' || manager."LastName" AS manager_name,
               hr."Id" AS hr_id, hr."FirstName" || ' ' || hr."LastName" AS hr_name,
               ROW_NUMBER() OVER (PARTITION BY u."DepartmentId" ORDER BY u."Id") AS team_no,
               COUNT(*) OVER (PARTITION BY u."DepartmentId") AS team_size
        FROM "Users" AS u
        JOIN "Companies" AS c ON c."Id" = u."CompanyId" AND c."Sector" = 'Yük testi'
        JOIN "UserRoles" AS ur ON ur."UserId" = u."Id"
        JOIN "Roles" AS r ON r."Id" = ur."RoleId"
        JOIN "Users" AS hr ON hr."CompanyId" = u."CompanyId" AND hr."LoginName" = 'ik'
        LEFT JOIN "Departments" AS d ON d."Id" = u."DepartmentId"
        LEFT JOIN "Users" AS manager ON manager."Id" = d."ManagerId";
        CREATE INDEX ON load_people (id);
        CREATE INDEX ON load_people (department_id, team_no);
        ANALYZE load_people;

        CREATE TEMP TABLE load_days ON COMMIT DROP AS
        SELECT day::date AS day
        FROM generate_series(current_date - 730, current_date - 1, interval '1 day') AS day
        WHERE extract(isodow FROM day) < 6;
        ANALYZE load_days;

        -- Her departman, her iş günü, 10 kişiye bir toplantı (en az bir)
        CREATE TEMP TABLE load_meetings ON COMMIT DROP AS
        SELECT pg_temp.time_id(started_at) AS id, company_id, department_id, team_size, owner_no, started_at,
               started_at + minutes * interval '1 minute' AS ended_at, minutes, title_no
        FROM (
            SELECT teams.company_id, teams.department_id, teams.team_size,
                   1 + floor(random() * teams.team_size)::int AS owner_no,
                   ((load_days.day + time '09:30') AT TIME ZONE 'Europe/Istanbul') + floor(random() * 420) * interval '1 minute' AS started_at,
                   15 + floor(random() * 45)::int AS minutes,
                   1 + floor(random() * 8)::int AS title_no
            FROM (SELECT DISTINCT company_id, department_id, team_size FROM load_people WHERE department_id IS NOT NULL) AS teams
            CROSS JOIN load_days
            CROSS JOIN LATERAL generate_series(1, GREATEST(1, round(teams.team_size / 10.0)::int)) AS meeting_no
        ) AS planned;
        ANALYZE load_meetings;

        UPDATE "Companies"
        SET "CreatedAt" = now() - interval '2 years', "ActivitySummarizedThrough" = current_date - 1
        WHERE "Sector" = 'Yük testi';

        UPDATE "Users" SET "CreatedAt" = now() - interval '2 years' WHERE "Id" IN (SELECT id FROM load_people);
        """;

    // ---------- İZİNLER ----------

    // Kişi başına 8 izin, 100 gün arayla: pazartesi başlar, 1-5 gün sürer (çakışma olmaz).
    // İleri tarihli olanların bir kısmı onay bekler; geçmiştekilerin %92'si onaylı, kalanı reddedilmiş ya da iptal.
    private const string LeaveRequests = """
        INSERT INTO "LeaveRequests" ("Id", "CompanyId", "UserId", "Type", "StartDate", "EndDate", "Days", "Reason", "Status", "CreatedAt", "IsDeleted")
        SELECT pg_temp.time_id(start_day - interval '14 days'), company_id, id,
               CASE WHEN type_dice < 0.7 THEN 'Annual' WHEN type_dice < 0.9 THEN 'Excuse' ELSE 'Sick' END,
               start_day, start_day + (days - 1), days, 'Yük testi izni',
               CASE WHEN start_day > current_date AND status_dice < 0.3 THEN 'PendingManager'
                    WHEN start_day > current_date AND status_dice < 0.5 THEN 'PendingHumanResources'
                    WHEN status_dice < 0.92 THEN 'Approved'
                    WHEN status_dice < 0.97 THEN 'Rejected'
                    ELSE 'Cancelled' END,
               start_day - interval '14 days', false
        FROM (
            SELECT p.id, p.company_id, 1 + floor(random() * 5)::int AS days, random() AS type_dice, random() AS status_dice,
                   date_trunc('week', current_date - 690 + leave_no * 100 + floor(random() * 80)::int)::date AS start_day
            FROM load_people AS p
            CROSS JOIN generate_series(0, 7) AS leave_no
            WHERE p.role = 'Employee'
        ) AS planned
        """;

    private const string LeaveRequestHistories = """
        INSERT INTO "LeaveRequestHistories" ("Id", "CompanyId", "LeaveRequestId", "Action", "ActorId", "ActorName", "ActorRole", "CreatedAt", "IsDeleted")
        SELECT pg_temp.time_id(event.at_time), l."CompanyId", l."Id", event.action, event.actor_id, event.actor_name, event.actor_role, event.at_time, false
        FROM "LeaveRequests" AS l
        JOIN load_people AS p ON p.id = l."UserId"
        CROSS JOIN LATERAL (VALUES
            ('Submitted', p.id, p.name, p.role, l."CreatedAt", true),
            ('ManagerApproved', p.manager_id, p.manager_name, 'DepartmentManager', l."CreatedAt" + interval '1 day',
                l."Status" IN ('PendingHumanResources', 'Approved', 'Cancelled')),
            ('ManagerRejected', p.manager_id, p.manager_name, 'DepartmentManager', l."CreatedAt" + interval '1 day', l."Status" = 'Rejected'),
            ('HumanResourcesApproved', p.hr_id, p.hr_name, 'HumanResources', l."CreatedAt" + interval '2 days', l."Status" IN ('Approved', 'Cancelled')),
            ('Cancelled', p.id, p.name, p.role, l."CreatedAt" + interval '3 days', l."Status" = 'Cancelled')
        ) AS event (action, actor_id, actor_name, actor_role, at_time, is_needed)
        WHERE event.is_needed
        """;

    // ---------- TOPLANTILAR VE GÖREVLERİ ----------

    private const string Meetings = """
        INSERT INTO "Meetings" ("Id", "CompanyId", "Title", "Type", "DepartmentId", "CreatedById", "OwnerId", "Status", "Capacity",
                                "StartedAt", "EndedAt", "EndReason", "CreatedAt", "IsDeleted")
        SELECT m.id, m.company_id,
               (ARRAY['Haftalık değerlendirme', 'Günlük kısa toplantı', 'Proje planı', 'Müşteri görüşmesi',
                      'Bütçe gözden geçirme', 'Eğitim', 'Sürüm hazırlığı', 'Süreç iyileştirme'])[m.title_no],
               'Department', m.department_id, owner.id, owner.id, 'Ended', 20, m.started_at, m.ended_at, 'EndedByOwner', m.started_at, false
        FROM load_meetings AS m
        JOIN load_people AS owner ON owner.department_id = m.department_id AND owner.team_no = m.owner_no
        """;

    // Açan kişi ve sıradaki 5 ekip arkadaşı
    private const string MeetingParticipants = """
        INSERT INTO "MeetingParticipants" ("Id", "CompanyId", "MeetingId", "UserId", "Status", "IsConnected",
                                           "FirstJoinedAt", "LastJoinedAt", "LastLeftAt", "ConnectedSeconds", "CreatedAt", "IsDeleted")
        SELECT pg_temp.time_id(m.started_at), m.company_id, m.id, person.id, 'Admitted', false,
               m.started_at, m.started_at, m.ended_at, m.minutes * 60, m.started_at, false
        FROM load_meetings AS m
        CROSS JOIN generate_series(0, 5) AS seat
        JOIN load_people AS person ON person.department_id = m.department_id AND person.team_no = (m.owner_no - 1 + seat) % m.team_size + 1
        """;

    // Toplantı başına bir görev, açan kişi sıradakine verir. 2 haftadan eskilerin neredeyse hepsi yapılmış.
    private const string MeetingTasks = """
        INSERT INTO "WorkTasks" ("Id", "CompanyId", "AssigneeId", "AssignedById", "Kind", "Title", "DueDate", "Status", "CompletedAt",
                                 "MeetingId", "MeetingState", "ReleasedAt", "CreatedAt", "IsDeleted")
        SELECT pg_temp.time_id(ended_at), company_id, assignee_id, owner_id, 'Meeting', 'Toplantıda verilen görev', ended_at::date + 7, status,
               CASE WHEN status <> 'ToDo' THEN LEAST(ended_at + interval '5 days', now()) END,
               meeting_id, 'Accepted', ended_at, ended_at, false
        FROM (
            SELECT m.id AS meeting_id, m.company_id, m.ended_at, assignee.id AS assignee_id, owner.id AS owner_id,
                   CASE WHEN m.ended_at < now() - interval '14 days'
                        THEN CASE WHEN m.dice < 0.98 THEN 'Done' WHEN m.dice < 0.99 THEN 'AwaitingApproval' ELSE 'ToDo' END
                        ELSE CASE WHEN m.dice < 0.4 THEN 'Done' WHEN m.dice < 0.6 THEN 'AwaitingApproval' ELSE 'ToDo' END
                   END AS status
            FROM (SELECT *, random() AS dice FROM load_meetings) AS m
            JOIN load_people AS owner ON owner.department_id = m.department_id AND owner.team_no = m.owner_no
            JOIN load_people AS assignee ON assignee.department_id = m.department_id AND assignee.team_no = m.owner_no % m.team_size + 1
        ) AS planned
        """;

    private const string MeetingTaskHistories = """
        INSERT INTO "WorkTaskHistories" ("Id", "CompanyId", "WorkTaskId", "Action", "ActorId", "ActorName", "CreatedAt", "IsDeleted")
        SELECT pg_temp.time_id(event.at_time), t."CompanyId", t."Id", event.action, event.actor_id, event.actor_name, event.at_time, false
        FROM "WorkTasks" AS t
        JOIN load_people AS assignee ON assignee.id = t."AssigneeId"
        JOIN load_people AS owner ON owner.id = t."AssignedById"
        CROSS JOIN LATERAL (VALUES
            ('Assigned', owner.id, owner.name, t."CreatedAt" - interval '5 minutes', true),
            ('Accepted', assignee.id, assignee.name, t."CreatedAt" - interval '4 minutes', true),
            ('Completed', assignee.id, assignee.name, t."CompletedAt", t."Status" <> 'ToDo')
        ) AS event (action, actor_id, actor_name, at_time, is_needed)
        WHERE t."Kind" = 'Meeting' AND event.is_needed
        """;

    // Kişi başına 30 kişisel görev: son 1 yıl ve önümüzdeki ay
    private const string PersonalTasks = """
        INSERT INTO "WorkTasks" ("Id", "CompanyId", "AssigneeId", "Kind", "Title", "DueDate", "Status", "CompletedAt", "CreatedAt", "IsDeleted")
        SELECT pg_temp.time_id(due_day - interval '7 days'), company_id, id, 'Personal', 'Kişisel görev ' || task_no, due_day,
               CASE WHEN is_done THEN 'Done' ELSE 'ToDo' END,
               CASE WHEN is_done THEN due_day - interval '1 day' END,
               due_day - interval '7 days', false
        FROM (
            SELECT p.id, p.company_id, task_no, due.day AS due_day, due.day < current_date AND random() < 0.95 AS is_done
            FROM load_people AS p
            CROSS JOIN generate_series(1, 30) AS task_no
            CROSS JOIN LATERAL (SELECT current_date - 360 + task_no * 13 + floor(random() * 10)::int AS day) AS due
        ) AS planned
        """;

    // ---------- GÖRÜŞMELER ----------

    // Her özel sohbette 2 görüntülü görüşme: %80'i açılmış, kalanı reddedilmiş ya da cevapsız
    private const string Calls = """
        INSERT INTO "Calls" ("Id", "CompanyId", "ConversationId", "CallerId", "CalleeId", "Status", "Outcome",
                             "AnsweredAt", "EndedAt", "DurationSeconds", "CreatedAt", "IsDeleted")
        SELECT pg_temp.time_id(called_at), company_id, conversation_id, caller_id, callee_id, 'Ended',
               CASE WHEN dice < 0.8 THEN 'Completed' WHEN dice < 0.9 THEN 'Declined' ELSE 'Missed' END,
               CASE WHEN dice < 0.8 THEN called_at + interval '10 seconds' END,
               called_at + CASE WHEN dice < 0.8 THEN (seconds + 10) * interval '1 second' ELSE interval '20 seconds' END,
               CASE WHEN dice < 0.8 THEN seconds ELSE 0 END, called_at, false
        FROM (
            SELECT pairs.*, random() AS dice, 60 + floor(random() * 1200)::int AS seconds,
                   (current_date - 1 - floor(random() * 720)::int + time '10:00') AT TIME ZONE 'Europe/Istanbul'
                       + floor(random() * 400) * interval '1 minute' AS called_at
            FROM (
                SELECT c."Id" AS conversation_id, c."CompanyId" AS company_id, first."UserId" AS caller_id, second."UserId" AS callee_id
                FROM "Conversations" AS c
                JOIN "ConversationMembers" AS first ON first."ConversationId" = c."Id"
                JOIN "ConversationMembers" AS second ON second."ConversationId" = c."Id" AND second."UserId" > first."UserId"
                WHERE c."Type" = 'Direct' AND first."UserId" IN (SELECT id FROM load_people)
            ) AS pairs
            CROSS JOIN generate_series(1, 2) AS call_no
        ) AS planned
        """;

    // ---------- BİLDİRİMLER VE İŞLEM KAYDI ----------

    // Kişi başına son 90 günde 60 bildirim, %80'i okunmuş
    private const string Notifications = """
        INSERT INTO "Notifications" ("Id", "UserId", "CompanyId", "Kind", "Title", "Text", "SentAt", "ReadAt", "CreatedAt", "IsDeleted")
        SELECT pg_temp.time_id(sent_at), id, company_id, kinds.kind, kinds.title, 'Yük testi bildirimi', sent_at,
               CASE WHEN random() < 0.8 THEN sent_at + interval '1 hour' END, sent_at, false
        FROM (
            SELECT p.id, p.company_id, now() - random() * interval '90 days' AS sent_at, 1 + floor(random() * 4)::int AS kind_no
            FROM load_people AS p
            CROSS JOIN generate_series(1, 60) AS notification_no
        ) AS planned
        JOIN (VALUES (1, 'LeaveApproved', 'İznin onaylandı'), (2, 'LeaveForwarded', 'İznin İK onayında'),
                     (3, 'MeetingInvitationMissed', 'Bir toplantı davetini kaçırdın'), (4, 'TeamMemberJoined', 'Ekibine yeni biri katıldı')
        ) AS kinds (kind_no, kind, title) ON kinds.kind_no = planned.kind_no
        """;

    // Kişi başına 2 yılda 200 kayıt, çoğu giriş. Zaman sırasıyla yazılır ki kayıt numaraları da zamanla artsın.
    private const string AuditLogs = """
        INSERT INTO "AuditLogs" ("Id", "CompanyId", "OccurredAt", "ActorKind", "ActorUserId", "ActorName", "ActorRole", "EventCode", "Category",
                                 "Severity", "TargetType", "TargetId", "TargetName", "Summary", "Changes", "Details", "IpAddress", "Device")
        SELECT pg_temp.time_id(occurred_at), planned.company_id, occurred_at, 'User', planned.id, planned.name, planned.role, events.code, events.category,
               events.severity, events.target_type, CASE WHEN events.target_type = 'Person' THEN planned.id END,
               CASE WHEN events.target_type = 'Person' THEN planned.name ELSE events.target_name END,
               'Yük testi kaydı', '[]'::jsonb, '[]'::jsonb, ('10.0.' || ip_part || '.' || ip_part)::inet, 'Chrome · Windows'
        FROM (
            SELECT p.id, p.company_id, p.name, p.role, now() - random() * interval '725 days' AS occurred_at,
                   floor(random() * 100)::int AS dice, floor(random() * 250)::int AS ip_part
            FROM load_people AS p
            CROSS JOIN generate_series(1, 200) AS record_no
        ) AS planned
        JOIN (VALUES
            (0, 89, 'auth.login_succeeded', 'Security', 'Info', 'Person', ''),
            (90, 93, 'auth.login_failed', 'Security', 'Info', 'Person', ''),
            (94, 94, 'security.forbidden', 'Security', 'Important', 'ApiEndpoint', 'GET /api/audit-logs'),
            (95, 97, 'people.work_info_changed', 'People', 'Info', 'Person', ''),
            (98, 99, 'reports.company_pdf', 'Viewing', 'Info', 'Report', 'Şirket raporu')
        ) AS events (from_dice, to_dice, code, category, severity, target_type, target_name) ON planned.dice BETWEEN events.from_dice AND events.to_dice
        ORDER BY occurred_at
        """;

    // ---------- RAPORLAR ----------

    // Son 1 yılın iş günleri: her gün kişilerin %92'si çevrimiçi. Saat dizisi 24 eleman, 12.00-13.00 öğle arası (0).
    private const string DailySummaries = """
        INSERT INTO "ActivityDailySummaries" ("Id", "CompanyId", "UserId", "Date", "PlannedWorkSeconds", "OnlineSeconds", "ActiveSeconds", "AwaySeconds",
                                              "MeetingSeconds", "CallSeconds", "FirstOnlineAt", "LastOnlineAt", "HourlyOnlineMinutes", "CreatedAt", "IsDeleted")
        SELECT pg_temp.time_id(written_at), company_id, id, day, 28800, online_seconds, online_seconds - away_seconds, away_seconds,
               floor(random() * 3600)::int, floor(random() * 900)::int,
               (day + time '09:00') AT TIME ZONE 'Europe/Istanbul' + floor(random() * 20) * interval '1 minute',
               (day + time '17:40') AT TIME ZONE 'Europe/Istanbul' + floor(random() * 20) * interval '1 minute',
               array_fill(0, ARRAY[9]) || ARRAY[50, 58, 55, 0, 57, 60, 52, 58, 48] || array_fill(0, ARRAY[6]),
               written_at, false
        FROM (
            SELECT p.id, p.company_id, d.day, (d.day + 1 + time '00:30') AT TIME ZONE 'Europe/Istanbul' AS written_at,
                   24000 + floor(random() * 4500)::int AS online_seconds, floor(random() * 5000)::int AS away_seconds
            FROM load_days AS d
            CROSS JOIN load_people AS p
            WHERE d.day >= current_date - 365 AND random() < 0.92
        ) AS planned
        """;

    // Son 90 günün ham aktifliği: geldi, uzaklaştı, döndü, çıktı. Herkes çıkmış durumda biter (açık oturum kalmaz).
    private const string ActivityEvents = """
        INSERT INTO "ActivityEvents" ("Id", "CompanyId", "UserId", "State", "OccurredAt", "CreatedAt", "IsDeleted")
        SELECT pg_temp.time_id(occurred_at), company_id, id, state, occurred_at, occurred_at, false
        FROM (
            SELECT p.id, p.company_id, moments.state,
                   (d.day + moments.at_time) AT TIME ZONE 'Europe/Istanbul' + p.team_no * interval '7 seconds' AS occurred_at
            FROM load_days AS d
            CROSS JOIN (VALUES ('Active', time '09:05'), ('Away', time '11:10'), ('Active', time '11:25'), ('Offline', time '17:50'))
                AS moments (state, at_time)
            CROSS JOIN load_people AS p
            WHERE d.day >= current_date - 90
        ) AS planned
        ORDER BY occurred_at
        """;
}