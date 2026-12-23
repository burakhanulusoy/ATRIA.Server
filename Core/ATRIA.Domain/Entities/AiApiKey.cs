using ATRIA.Domain.Entities.Common;

namespace ATRIA.Domain.Entities;

// Yapay zekâ servisinin (OpenAI) API anahtarı. Aynı anda tek anahtar kullanılır (RetiredAt boş olan).
// Yeni anahtara geçilince eskisinin şifreli değeri SİLİNİR; satırı kalır, harcaması ona bağlı görünmeye devam eder.
// Kararlar: proje notları, "Yapay zekâ modülü kararları".
public class AiApiKey : BaseEntity
{
    public string Name { get; set; } = string.Empty;          // "Aralık anahtarı"
    public string LastFour { get; set; } = string.Empty;      // Ekranda "•••• 7Kq2"
    public string? EncryptedValue { get; set; }               // AES-256-GCM, bu kaydın Id'sine bağlı. Emekli anahtarda boş.
    public string AddedByName { get; set; } = string.Empty;   // Ekleyenin o anki adı

    public DateTime? RetiredAt { get; set; }                  // Boşsa kullanılan anahtar
}