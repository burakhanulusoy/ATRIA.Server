namespace ATRIA.API.AiTrial;

// ---------- İSTEK VE CEVAPLAR ----------

// POST /api/dev/ai-trial gövdesi. Names'in ilki toplantıyı yönetir ("Bitir ve özetle" düğmesi ondadır).
public record CreateAiTrialRequest(string? Title, string? PublicUrl, List<string>? Names);

public record AiTrialLink(string Name, bool IsHost, string Url);

public record CreatedAiTrial(string Title, List<AiTrialLink> Links);

// POST /join gövdesi: "Kabul ediyorum" true, "Sesim yazıya çevrilmesin" false
public record JoinAiTrialRequest(bool Accepted);

public record AiTrialJoinResult(string ServerUrl, string Token);

public record AiTrialMe(string Name, bool IsHost, string Title);

public record AiTrialAudioResult(string Text);

// Sayfanın 3 saniyede bir istediği durum. Lines: sadece son görülenden sonraki satırlar.
public record AiTrialState(
    AiTrialStatus Status,
    List<AiTrialGuestState> Guests,
    List<AiTrialLine> Lines,
    double TranscribedMinutes,
    decimal CostUsd,
    AiTrialSummary? Summary,
    string? FailureMessage);

public record AiTrialGuestState(string Name, bool IsHost, bool? Accepted, bool IsOnline);


// ---------- TOPLANTI ----------

public enum AiTrialStatus
{
    Collecting = 1,    // Konuşuluyor, sesler yazıya çevriliyor
    Summarizing = 2,   // "Bitir" denildi, özet hazırlanıyor
    Ready = 3,         // Özet hazır
    Failed = 4         // Özet çıkarılamadı (yönetici tekrar deneyebilir)
}

// Konuşma metninin bir satırı: kim, ne zaman, ne dedi. Sequence: sayfanın "bundan sonrasını ver" demesi için.
public record AiTrialLine(int Sequence, string Speaker, DateTime StartedAt, double Seconds, string Text);


// ---------- ÖZET ----------

public record AiTrialSummary(
    string Text,
    List<AiTrialSummaryItem> Decisions,
    List<AiTrialSummaryItem> Topics,
    List<AiTrialSummaryItem> OpenIssues,
    int DroppedDecisionCount,          // Konuşmada dayanağı bulunamadığı için atılan karar sayısı
    bool HasUnrecordedSpeakers);       // Sesinin çevrilmesini istemeyen biri vardı

// Evidence: bu maddenin dayandığı konuşma satırları ("14:05 Zeynep: ..."). Doğruluğu gözle kontrol etmek için.
public record AiTrialSummaryItem(string Text, string? Note, List<string> Evidence);


// Kullanıcıya gösterilebilecek hata (anahtar yanlış, bakiye yok...). Mesajı olduğu gibi ekrana yazılır.
public class AiTrialException(string message) : Exception(message);