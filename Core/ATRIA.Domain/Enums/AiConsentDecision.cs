namespace ATRIA.Domain.Enums;

// Müdürün yapay zekâ yazısına verdiği cevap. Veritabanında metin olarak tutulur.
public enum AiConsentDecision
{
    Accepted = 1,    // "Kabul ediyorum"
    Declined = 2,    // "Şimdi değil"
    TurnedOff = 3    // Kabul etmişti, sonradan Şirket yönetiminden kapattı
}