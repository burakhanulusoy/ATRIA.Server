using ATRIA.Application.Features.MeetingSummaries.Results;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Meetings.Results;

// Geçmiş listesinin (toplantı tablosu) bir satırı
public class MeetingHistoryItemResult
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public MeetingType Type { get; set; }
    public string? DepartmentName { get; set; }
    public string CreatedByName { get; set; } = string.Empty;   // Açan kişi
    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public int DurationMinutes { get; set; }
    public MeetingEndReason? EndReason { get; set; }
    public int AttendeeCount { get; set; }                       // Odaya giren kişi sayısı
    public int TaskCount { get; set; }                           // Kişilere düşen görev sayısı
}

// Tutanak paneli (PDF de aynı içerikten çizilir). İçerik bakan kişinin yetkisine göre doldurulur.
public class MeetingMinutesResult
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public MeetingType Type { get; set; }
    public string? DepartmentName { get; set; }
    public string CreatedByName { get; set; } = string.Empty;   // Açan
    public string OwnerName { get; set; } = string.Empty;       // Toplantı bittiğindeki yönetici
    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public int DurationMinutes { get; set; }
    public MeetingEndReason? EndReason { get; set; }

    // true: görevlerin bütün olaylarını görüyor (yönetim). false: sadece kendi görevlerinin olaylarını.
    public bool ShowsAllTaskEvents { get; set; }

    // Yapay zekâ özeti. Boşsa o toplantıda not alma hiç açılmamıştır, ekranda bir şey gösterilmez.
    public MeetingSummaryResult? Summary { get; set; }

    public List<MeetingMinutesParticipantResult> Participants { get; set; } = [];
    public List<MeetingMinutesTaskResult> Tasks { get; set; } = [];
}

// Tutanaktaki katılımcı: katılanlar (ilk giriş sırasıyla), çıkarılanlar, davet edilip gelmeyenler
public class MeetingMinutesParticipantResult
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;           // Ünvan
    public MeetingAttendance Attendance { get; set; }
    public DateTime? FirstJoinedAt { get; set; }
    public int ConnectedMinutes { get; set; }                    // Odada kaldığı toplam süre
}

// Tutanaktaki görev. Durum CANLI: kişiye düştüyse Görevlerim'deki şu anki durumu (status), düşmediyse state
// (Withdrawn: kaldırıldı, Cancelled: iptal oldu).
public class MeetingMinutesTaskResult
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Note { get; set; }
    public Guid AssigneeId { get; set; }
    public string AssigneeName { get; set; } = string.Empty;
    public DateOnly DueDate { get; set; }
    public MeetingTaskState State { get; set; }
    public WorkTaskStatus? Status { get; set; }                  // Sadece kişiye düşen görevde dolu
    public bool IsOverdue { get; set; }
    public DateTime? CompletedAt { get; set; }
    public bool CompletedLate { get; set; }                      // "Geç yapıldı"
    public List<MeetingMinutesEventResult> Events { get; set; } = [];   // Görmeye yetkisi yoksa boş
}

// Görev geçmişinin bir olayı
public class MeetingMinutesEventResult
{
    public WorkTaskAction Action { get; set; }
    public string ActorName { get; set; } = string.Empty;
    public string? Note { get; set; }                            // Ret / iptal gerekçesi, iade notu, sistem açıklaması
    public DateTime OccurredAt { get; set; }
}