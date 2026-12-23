namespace ATRIA.Domain.Enums;

// Destek talebinin konusu. Veritabanında metin olarak durur.
public enum SupportTopic
{
    TechnicalProblem = 1,   // Teknik sorun
    HowTo = 2,              // Nasıl yapılır
    Subscription = 3,       // Abonelik (sadece müdür açabilir)
    Security = 4,           // Güvenlik
    Other = 5,              // Öneri ve diğer
    LoginProblem = 6        // Giriş yapamayan (giriş sayfasındaki form; müdür ve İK seçemez)
}