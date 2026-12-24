using System.Text.Json.Nodes;

namespace ATRIA.Application.Contracts.Infrastructure;

// Yapay zekâ servisi (şimdi OpenAI). Başka servise geçilirse sadece bu arayüzün yeni uygulaması yazılır.
// Özellikler bunu doğrudan KULLANMAZ: AiClient kullanır (yedek model, masraf kaydı ve uyarılar orada).
// Hata olursa hepsi AiProviderException fırlatır.
public interface IAiProvider
{
    // Test modu: dışarıya istek gitmez, hazır cevap döner, masraf olmaz (sadece geliştirme)
    bool IsTestMode { get; }

    // Anahtar geçerli mi, servis ayakta mı? Ücretsiz; Sistem durumu 5 dakikada bir çağırır.
    Task CheckKeyAsync(string apiKey, CancellationToken cancellationToken = default);

    Task<AiReply<AiTranscript>> TranscribeAsync(string apiKey, string model, AiTranscriptionRequest request, CancellationToken cancellationToken = default);

    // Cevap, verilen şemaya uyan JSON metnidir
    Task<AiReply<string>> GenerateAsync(string apiKey, string model, AiGenerationRequest request, CancellationToken cancellationToken = default);

    Task<AiReply<IReadOnlyList<float[]>>> EmbedAsync(string apiKey, string model, IReadOnlyList<string> texts, CancellationToken cancellationToken = default);
}

// Wav: 16 kHz, tek kanal, 16 bit. Names: katılımcı adları, model duyunca doğru yazsın diye.
// WithConfidence: modelin kendine ne kadar güvendiği de istensin mi? Her model desteklemez.
public record AiTranscriptionRequest(byte[] Wav, string Topic, IReadOnlyList<string> Names, bool WithConfidence = false);

// Confidence: 0 ile 1 arası; istenmediyse ya da model vermediyse boş
public record AiTranscript(string Text, double? Confidence);

// Instructions: kurallar, Content: işlenecek metin (sadece veri), Schema: cevabın biçimi
public record AiGenerationRequest(string Instructions, string Content, string SchemaName, JsonObject Schema);

public record AiReply<T>(T Value, AiUsage Usage);

public record AiUsage(long InputTokens, long OutputTokens, decimal AudioSeconds);

public enum AiFailureKind
{
    NoKey = 1,              // Atria'da anahtar yok
    InvalidKey = 2,         // Anahtar yanlış ya da silinmiş
    NoBalance = 3,          // Hesapta bakiye yok
    NoPermission = 4,       // Anahtarın bu modele izni yok
    ModelNotFound = 5,
    Busy = 6,               // Çok yoğun (429)
    Unavailable = 7,        // Ulaşılamadı ya da sunucu hatası
    Rejected = 8,           // İstek kabul edilmedi (model bu işe uygun değil gibi)
    UnreadableAnswer = 9,   // Cevap geldi ama okunamadı
    CompanyClosed = 10,     // Şirkette yapay zekâ kapalı ya da durdurulmuş (istek hiç gitmedi)
    LimitReached = 11       // Şirketin aylık hakkı doldu (istek hiç gitmedi)
}

public class AiProviderException(AiFailureKind kind) : Exception($"Yapay zekâ isteği başarısız: {kind}")
{
    public AiFailureKind Kind { get; } = kind;
}