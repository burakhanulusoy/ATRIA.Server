using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Calls.Results;

// "Ara" ve "Aç" cevabı: tarayıcı ServerUrl + Token ile LiveKit odasına bağlanır.
// Arayan çalarken odaya girer (kendi kamerasını görür, karşı tarafı bekler); aranan "Aç" deyince girer.
public class CallJoinResult
{
    public Guid CallId { get; set; }
    public Guid ConversationId { get; set; }
    public CallStatus Status { get; set; }
    public string RoomName { get; set; } = string.Empty;
    public string ServerUrl { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
}

// Kişinin şu an çalan ya da süren araması (sayfa yenilenince ekran kaldığı yerden devam etsin).
// Bağlantı bilgisi sadece odada olması gerekiyorsa dolu: süren görüşme ya da arayanın çalan araması.
public class CurrentCallResult
{
    public Guid CallId { get; set; }
    public Guid ConversationId { get; set; }
    public CallStatus Status { get; set; }
    public bool IsCaller { get; set; }
    public Guid PartnerId { get; set; }
    public string PartnerName { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; }          // Çalmaya başladığı an
    public DateTime? AnsweredAt { get; set; }        // Süre sayacı buradan

    public string? RoomName { get; set; }
    public string? ServerUrl { get; set; }
    public string? Token { get; set; }
}