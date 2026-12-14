using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Meetings.Results;

// "Toplantı başlat" ve "Katıl" cevabı.
//   IsWaiting = false: içeri alındın, ServerUrl + Token ile LiveKit'e bağlan
//   IsWaiting = true : bekleme odasındasın; kabul edilince SignalR haber verir, "Katıl" tekrar çağrılır
public class MeetingJoinResult
{
    public Guid MeetingId { get; set; }
    public bool IsWaiting { get; set; }
    public string? RoomName { get; set; }
    public string? ServerUrl { get; set; }
    public string? Token { get; set; }
}

// Süren toplantılar listesinin bir kartı
public class LiveMeetingResult
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public MeetingType Type { get; set; }
    public string? DepartmentName { get; set; }        // Departman toplantısında hangi kat
    public string OwnerName { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; }
    public int Capacity { get; set; }
    public int ConnectedCount { get; set; }            // "6/10 kişi"
    public MeetingParticipantStatus? MyStatus { get; set; }
    public bool CanJoinDirectly { get; set; }          // İçeride ya da davetli: "Katıl" doğrudan odaya sokar
    public bool CanRequest { get; set; }               // Davetsiz ama istek gönderebilir: "Katılma isteği gönder"
    public DateTime? EmptySince { get; set; }          // Doluysa oda boş: kart "Boş · birazdan kapanacak" (5 dk sonra kapanır)
}

// Toplantının bir kişisi (katılımcılar, davetliler, bekleme odası)
public class MeetingParticipantResult
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? ProfilePhotoUrl { get; set; }
    public MeetingParticipantStatus Status { get; set; }
    public bool IsConnected { get; set; }
}

// Toplantı sayfası. Listeler yetkiye göre dolar:
//   Participants ve Invited: içerideki herkes ve kabul edebilenler görür
//   Requests (bekleme odası): sadece kabul edebilenler görür
public class MeetingDetailResult
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public MeetingType Type { get; set; }
    public string? DepartmentName { get; set; }
    public Guid OwnerId { get; set; }
    public string OwnerName { get; set; } = string.Empty;
    public MeetingStatus Status { get; set; }
    public int Capacity { get; set; }
    public DateTime StartedAt { get; set; }
    public MeetingParticipantStatus? MyStatus { get; set; }
    public bool IsOwner { get; set; }
    public bool CanAdmit { get; set; }
    public bool CanInvite { get; set; }
    public List<MeetingParticipantResult> Participants { get; set; } = [];
    public List<MeetingParticipantResult> Invited { get; set; } = [];
    public List<MeetingParticipantResult> Requests { get; set; } = [];
}


// Toplantı sohbetinin bir mesajı
public class MeetingMessageResult
{
    public Guid Id { get; set; }
    public Guid SenderId { get; set; }
    public string SenderName { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }     // UTC
}




// Toplantının görev listesindeki bir görev, BAKAN KİŞİYE göre (kural: MeetingTaskRules.ToResult)
public class MeetingTaskResult
{
    public Guid Id { get; set; }
    public Guid AssigneeId { get; set; }
    public string AssigneeName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Note { get; set; }
    public DateOnly DueDate { get; set; }
    public MeetingTaskState State { get; set; }          // Başkalarına reddedilen görev "Pending" görünür
    public string? RejectionReason { get; set; }         // Sadece yönetici ve görevin sahibi görür
    public string? CancelRequestReason { get; set; }     // Doluysa yanıt bekleyen iptal isteği (yönetici ve sahibi görür)
    public bool IsMine { get; set; }
    public bool CanRespond { get; set; }                 // "Onaylıyorum / Reddet" penceresi
    public bool CanRequestCancel { get; set; }           // "İptal iste" düğmesi
}
