namespace ATRIA.Application.Contracts.Infrastructure;

// Desteğin arka plan işi (uygulaması Infrastructure'da: HangfireSupportJobScheduler).
public interface ISupportJobScheduler
{
    // Giriş yapamayan kişiye cevabın e-postası (SupportAnswerEmailJob). Kuyruğa sadece mesajın Id'si yazılır:
    // cevabın metni Hangfire tablosunda açık durmasın.
    void EnqueueAnswerEmail(Guid messageId);
}