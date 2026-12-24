namespace ATRIA.Domain.Constants;

// Not almanın sayısal kuralları (kararlar: proje notları, "Not alma kararları (24 Aralık 2026)")
public static class MeetingNotesLimits
{
    // Açık unutulmasın diye yöneticiye bu aralıkla "devam etsin mi?" sorulur; süresinde cevap gelmezse not alma durur
    public static readonly TimeSpan AskEvery = TimeSpan.FromHours(2);
    public static readonly TimeSpan AnswerWithin = TimeSpan.FromMinutes(5);

    // "4 kişiden 3'ü kabul etti" odada en az bu kadar kişi varken görünür: azında sayı kimin istemediğini ele verir
    public const int MinPeopleForCount = 4;

    public const int ConsentRetentionYears = 2;


    // ---------- Konuşma parçaları ----------
    public const decimal MinPartSeconds = 0.3m;
    public const int MaxPartSeconds = 30;

    // İnternet ya da yapay zekâ kesilince konuşma tarayıcıda en fazla bu kadar bekler
    public static readonly TimeSpan MaxWaitInBrowser = TimeSpan.FromMinutes(10);

    // Toplantı ya da not alma biterken söylenen son cümle bu süre içinde gelirse alınır
    public static readonly TimeSpan LateAudio = TimeSpan.FromMinutes(2);



    // Özet, son cümleler yola çıksın diye toplantı bittikten bu kadar sonra başlar
    public static readonly TimeSpan SummaryDelay = TimeSpan.FromSeconds(20);


    // Bu kadar sürede bitmeyen yazıya çevirme yarım kalmıştır (uygulama o an kapanmış), yeniden denenebilir
    public static readonly TimeSpan AbandonedAfter = TimeSpan.FromMinutes(5);

    // Özeti çıkmayan konuşma en geç 24 saatte silinir; silen iş saatte bir çalışır
    public static readonly TimeSpan SpeechRetention = TimeSpan.FromHours(23);
}