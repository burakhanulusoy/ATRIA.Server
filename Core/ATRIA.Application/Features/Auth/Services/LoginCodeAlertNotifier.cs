using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Domain.Entities;
using System.Globalization;

namespace ATRIA.Application.Features.Auth.Services;

// Girişte kod 5 kez yanlış girildi. Buraya gelen kişi şifreyi BİLİYOR: şifre başkasının elinde olabilir diye hesap sahibine
// "Bu işlemi ben yapmadım" düğmeli e-posta gider. Kod sayısı sınırlı olduğu için (saatte 5) e-posta da sınırlıdır.
// İşlem kaydını (auth.verification_failed) VerificationCodeService yazar.
public class LoginCodeAlertNotifier(
    SuspiciousActivityLinks reportLinks,
    IRepository<Company> companyRepository,
    IUnitOfWork unitOfWork,
    IRequestContext requestContext,
    IEmailQueue emailQueue)
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    private const string EmailTitle = "Şifreniz doğru girildi ama kod doğrulanamadı";
    private const string UnknownText = "Bilinmiyor";

    public async Task NotifyAttemptsExhaustedAsync(AppUser user, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(user.Email))
        {
            return;
        }

        DateTime now = DateTime.UtcNow;
        Company? company = user.CompanyId is Guid companyId ? await companyRepository.GetByIdAsync(companyId) : null;
        IssuedLink? reportLink = reportLinks.TryIssue(user, EmailTitle, now);

        var email = new LoginCodeFailedEmail(
            ToEmail: user.Email,
            ToName: user.FullName,
            CompanyName: company?.Name ?? "Atria",
            AttemptedAtText: AppTimeZone.ToTurkeyTime(now).ToString("d MMMM yyyy, HH:mm", Turkish),
            IpAddressText: IpAddressDisplay.Format(requestContext.IpAddress),
            DeviceText: requestContext.Device ?? UnknownText,
            ReportLinkToken: reportLink?.Value);

        // Önce bilet yazılır, sonra e-posta kuyruğa girer
        await unitOfWork.SaveChangesAsync(cancellationToken);
        emailQueue.Enqueue(service => service.SendLoginCodeFailedAsync(email, CancellationToken.None));
    }
}