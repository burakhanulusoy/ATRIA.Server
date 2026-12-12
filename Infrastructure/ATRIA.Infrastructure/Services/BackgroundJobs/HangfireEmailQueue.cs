using ATRIA.Application.Contracts.Infrastructure;
using Hangfire;
using System.Linq.Expressions;

namespace ATRIA.Infrastructure.Services.BackgroundJobs;

// IEmailQueue'nun Hangfire ile uygulanışı.
//
// Enqueue ne yapar? İşi HEMEN çalıştırmaz. "IEmailService.SendLeaveApprovedAsync(şu değerlerle)" bilgisini
// PostgreSQL'deki hangfire şemasına bir satır olarak yazar ve hemen döner (birkaç milisaniye).
// Arka planda çalışan Hangfire işçisi (AddHangfireServer) bu satırı alır, yeni bir DI scope açar,
// IEmailService'i oluşturur ve metodu çağırır. Hata olursa işi bekletip tekrar dener (varsayılan: 10 deneme,
// aralar giderek uzar). Uygulama kapansa bile iş veritabanında durduğu için kaybolmaz.
public class HangfireEmailQueue(IBackgroundJobClient backgroundJobClient) : IEmailQueue
{
    public void Enqueue(Expression<Func<IEmailService, Task>> sendEmail)
    {
        backgroundJobClient.Enqueue(sendEmail);
    }
}