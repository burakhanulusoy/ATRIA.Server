using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Auth.Commands;
using ATRIA.Application.Features.Auth.Helpers;
using ATRIA.Application.Features.Auth.Models;
using ATRIA.Application.Features.Auth.Results;
using ATRIA.Application.Features.Auth.Services;
using ATRIA.Application.Options;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace ATRIA.Application.Features.Auth.Handlers;

// Girişin 1. adımı: şirket, kullanıcı, kilit, şifre ve hesap durumu. Hepsi tamamsa kod gönderilir ve cevapta TwoFactor döner.
// Kararlar: proje notları, "İki adımlı giriş kararları (23 Aralık 2026)".
public class LoginCommandHandler(
    UserManager<AppUser> userManager,
    IRepository<Company> companyRepository,
    IUnitOfWork unitOfWork,
    IOptions<TwoFactorOptions> twoFactorOptions,
    LoginTicketService loginTickets,
    LoginCodeService loginCodes,
    LoginCompleter loginCompleter,
    TrustedDeviceService trustedDevices,
    LoginAuditService loginAudit)
    : IRequestHandler<LoginCommand, BaseResult<LoginResult>>
{
    // Şirket kodu, kullanıcı adı ya da şifre yanlışsa HEP bu mesaj: hangisinin yanlış olduğunu söylemiyoruz.
    private const string InvalidCredentialsMessage = "Şirket kodu, kullanıcı adı ya da şifre hatalı.";

    public async Task<BaseResult<LoginResult>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        // Kullanıcının yazdıklarını düzenle: baştaki/sondaki boşlukları at.
        // Şirket kodları büyük harfle ("ABC-4821"), kullanıcı adları küçük harfle ("ahmet.yilmaz") tutuluyor.
        string companyCode = request.CompanyCode.Trim().ToUpperInvariant();
        string loginName = request.LoginName.Trim().ToLowerInvariant();

        // ---------- 1) ŞİRKET VE IDENTITY KULLANICI ADI ----------
        Company? company = null;
        string userName;

        if (string.IsNullOrEmpty(companyCode))
        {
            // Şirket kodu yok → uygulama sahibi girişi. Onun UserName'i sadece kullanıcı adı.
            userName = loginName;
        }
        else
        {
            // Companies tablosunda sadece soft delete filtresi var (şirket filtresi yok), kod ile bulabiliriz.
            company = await companyRepository.GetFirstAsync(c => c.Code == companyCode);
            if (company == null)
            {
                await RecordFailedAsync(LoginFailureReasons.UnknownCompany, null, null, cancellationToken);
                return BaseResult<LoginResult>.Unauthorized(InvalidCredentialsMessage);
            }

            if (company.Status == CompanyStatus.Suspended)
            {
                await RecordFailedAsync(LoginFailureReasons.CompanySuspended, null, company, cancellationToken);
                return BaseResult<LoginResult>.Forbidden("Şirketinizin hesabı askıya alınmış. Yöneticinizle iletişime geçin.");
            }

            userName = $"{company.Code}:{loginName}";   // "ABC-4821:ahmet.yilmaz"
        }

        // ---------- 2) KULLANICI ----------
        AppUser? user = await userManager.FindByNameAsync(userName);
        if (user == null)
        {
            await RecordFailedAsync(LoginFailureReasons.UnknownUser, null, company, cancellationToken);
            return BaseResult<LoginResult>.Unauthorized(InvalidCredentialsMessage);
        }

        // Ek güvenlik: şirket kodu olmadan sadece uygulama sahibi (şirketi olmayan) girebilir.
        // Kayıtta hesap bilinmeyen sayılır: şirket kodu girilmeden bir şirket hesabı denenmiş.
        if (company == null && user.CompanyId != null)
        {
            await RecordFailedAsync(LoginFailureReasons.MissingCompanyCode, null, null, cancellationToken);
            return BaseResult<LoginResult>.Unauthorized(InvalidCredentialsMessage);
        }

        // ---------- 3) KİLİT ----------
        // 5 hatalı denemeden sonra Identity hesabı 15 dakika kilitler (ServiceRegistration'daki Lockout ayarları).
        if (await userManager.IsLockedOutAsync(user))
        {
            await RecordFailedAsync(LoginFailureReasons.AccountLocked, user, company, cancellationToken);
            return BaseResult<LoginResult>.Unauthorized("Çok fazla hatalı deneme yapıldı. Lütfen 15 dakika sonra tekrar deneyin.");
        }

        // ---------- 4) ŞİFRE ----------
        // CheckPasswordAsync: yazılan şifreyi hash'leyip veritabanındaki hash ile karşılaştırır.
        bool passwordCorrect = await userManager.CheckPasswordAsync(user, request.Password);
        if (!passwordCorrect)
        {
            // Hatalı deneme sayısını 1 artır. 5'e ulaşınca Identity hesabı kendisi kilitler.
            await userManager.AccessFailedAsync(user);

            // Bu denemeyle mi kilitlendi? Öyleyse kayda kilit de yazılır ve hesap sahibine e-posta gider.
            bool lockedNow = await userManager.IsLockedOutAsync(user);
            await loginAudit.RecordFailedAsync(new LoginFailure
            {
                Reason = LoginFailureReasons.WrongPassword,
                User = user,
                Company = company,
                LockedNow = lockedNow
            }, cancellationToken);

            return BaseResult<LoginResult>.Unauthorized(InvalidCredentialsMessage);
        }

        // ---------- 5) HESAP DURUMU (şifre doğruysa, özel mesaj göstermek güvenli) ----------
        if (user.Status == AccountStatus.Closed)
        {
            await RecordFailedAsync(LoginFailureReasons.AccountClosed, user, company, cancellationToken);
            return BaseResult<LoginResult>.Forbidden("Hesabınız kapatılmış. Şirketinizin yöneticisi veya İK ile iletişime geçin.");
        }

        // Kişi "Bu işlemi ben yapmadım" ile hesabını güvenliğe aldı (Profilim P8): yeniden açılana kadar giriş yok
        if (user.SecuredAt is not null)
        {
            await RecordFailedAsync(LoginFailureReasons.AccountSecured, user, company, cancellationToken);
            bool isManager = await userManager.IsInRoleAsync(user, RoleNames.Manager);
            return BaseResult<LoginResult>.Forbidden(SecureAccountMessages.LoginClosedFor(isManager));
        }

        if (user.Status == AccountStatus.Draft)
        {
            // Taslak kişinin henüz hesabı yok (şifresi de olmaz); buraya normalde hiç gelinmez.
            await RecordFailedAsync(LoginFailureReasons.AccountDraft, user, company, cancellationToken);
            return BaseResult<LoginResult>.Unauthorized(InvalidCredentialsMessage);
        }

        // ---------- 6) ŞİFRE DOĞRU ----------
        // Hatalı deneme sayacını sıfırla (önceki yanlış denemeler unutulsun).
        await userManager.ResetAccessFailedCountAsync(user);

        // Geliştirmede iki adımlı giriş kapatıldıysa (TwoFactor:Enabled) oturum hemen açılır
        if (!twoFactorOptions.Value.Enabled)
        {
            LoginResult session = await loginCompleter.CompleteAsync(user, request.RememberMe, "Kapalı (geliştirme)", cancellationToken);
            return BaseResult<LoginResult>.Success(session);
        }

        // Güvenilen cihaz (X-Trusted-Device başlığı): kod sorulmaz. LastUsedAt, LoginCompleter'ın kaydıyla yazılır.
        DateTime now = DateTime.UtcNow;
        TrustedDevice? trustedDevice = await trustedDevices.FindCurrentAsync(user, now, cancellationToken);
        if (trustedDevice is not null)
        {
            trustedDevice.LastUsedAt = now;
            LoginResult session = await loginCompleter.CompleteAsync(user, request.RememberMe, "Güvenilen cihaz", cancellationToken);
            return BaseResult<LoginResult>.Success(session);
        }


        // ---------- 7) KOD ADIMI ----------
        // Oturum burada AÇILMAZ: 10 dakikalık giriş bileti verilir ve telefona kod gider. Token'lar, son giriş zamanı ve
        // başarılı giriş kaydı kod doğrulanınca (VerifyLoginCodeHandler). Bilet koddan ÖNCE kaydedilir: SMS gidemese de
        // kişi "Tekrar gönder" ya da "Kodu e-postayla gönder" diyebilsin.
        IssuedLoginTicket ticket = loginTickets.Issue(user, request.RememberMe);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        LoginChallengeResult challenge = await loginCodes.SendAsync(user, VerificationChannel.Sms, ticket, cancellationToken);

        return BaseResult<LoginResult>.Success(new LoginResult { TwoFactor = challenge });
    }

    // Başarısız girişin kaydı (kilitlenmeyen durumlar için kısa yol)
    private async Task RecordFailedAsync(string reason, AppUser? user, Company? company, CancellationToken cancellationToken)
    {
        await loginAudit.RecordFailedAsync(new LoginFailure
        {
            Reason = reason,
            User = user,
            Company = company
        }, cancellationToken);
    }
}