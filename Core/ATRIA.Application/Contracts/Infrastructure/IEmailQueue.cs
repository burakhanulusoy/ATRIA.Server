using System.Linq.Expressions;

namespace ATRIA.Application.Contracts.Infrastructure;

// E-postayı HEMEN göndermek yerine kuyruğa bırakır. Kuyruğu bir arka plan işçisi (Hangfire) okur ve gönderir.
// Faydası: SMTP yavaşlasa ya da hata verse bile kullanıcının isteği (örneğin "Onayla") beklemeden döner;
// gönderim başarısız olursa işçi bir süre sonra tekrar dener.
//
// Application Hangfire'ı TANIMAZ, sadece bu arayüzü bilir. Uygulaması Infrastructure'da (HangfireEmailQueue).
//
// Kullanım:
//     emailQueue.Enqueue(service => service.SendLeaveApprovedAsync(email, CancellationToken.None));
//
// Expression nedir? Lambda burada ÇALIŞTIRILMAZ; "hangi metot, hangi değerlerle" bilgisi veri olarak saklanır.
// Hangfire bu bilgiyi veritabanına yazar, işçi sırası gelince IEmailService'i oluşturup metodu o değerlerle çağırır.
// DİKKAT: Expression içinde isteğe bağlı parametre atlanamaz (derleyici kuralı); CancellationToken.None açıkça yazılır.
// Hangfire o yere kendi iptal jetonunu koyar (uygulama kapanırken iş yarıda kesilebilsin diye).
public interface IEmailQueue
{
    void Enqueue(Expression<Func<IEmailService, Task>> sendEmail);
}