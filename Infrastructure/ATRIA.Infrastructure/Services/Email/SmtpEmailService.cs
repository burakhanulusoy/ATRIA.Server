using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Infrastructure.Options;
using MailKit;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using MailKitSmtpClient = MailKit.Net.Smtp.SmtpClient;

namespace ATRIA.Infrastructure.Services.Email;

// IEmailService'in SMTP (MailKit) ile yazılmış hali. Şablonlar EmailTemplates'te.
//
// "using MailKitSmtpClient = ...": .NET'in kendi System.Net.Mail.SmtpClient sınıfıyla adı aynı olduğu için
// karışmasın diye MailKit'inkine takma ad veriyoruz.
public class SmtpEmailService(IOptions<EmailOptions> emailOptions) : IEmailService
{
    // csproj'daki LogicalName ile AYNI olmalı.
    private const string LogoResourceName = "Atria.Email.Logo.png";

    // Logo bir kez okunur ve bellekte tutulur. static: bütün SmtpEmailService nesneleri aynı byte dizisini kullanır.
    // Her e-postada dosyayı yeniden okumaya gerek yok; logo uygulama çalıştığı sürece değişmez.
    private static readonly byte[] LogoBytes = LoadLogo();

    public async Task SendAccountCreatedAsync(LoginCredentialsEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.AccountCreated(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, email.FullName, subject, htmlBody, textBody, cancellationToken);
    }

    // Bütün e-postaların ortak gönderme işi. Yeni e-posta türleri de bunu kullanacak.
    private async Task SendAsync(string toEmail, string toName, string subject, string htmlBody, string textBody, CancellationToken cancellationToken)
    {
        EmailOptions options = emailOptions.Value;

        if (options.SendingDisabled)
        {
            return;
        }

        // 1) E-postayı oluştur
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(options.SenderName, options.SenderEmail));   // Gelen kutusunda "Atria" görünür
        message.To.Add(new MailboxAddress(toName, toEmail));
        message.Subject = subject;

        // HTML + düz metin birlikte: program HTML gösterebiliyorsa HTML'i, gösteremiyorsa düz metni gösterir.
        var bodyBuilder = new BodyBuilder
        {
            HtmlBody = htmlBody,
            TextBody = textBody
        };

        // Logoyu e-postanın İÇİNE göm (CID yöntemi).
        // LinkedResources: HTML'in içinde kullanılan, e-postayla birlikte giden dosyalar. Ek (attachment) olarak
        // görünmezler, HTML'in parçası sayılırlar. ContentId'ye verdiğimiz "atria-logo", şablondaki
        // <img src="cid:atria-logo"> ile eşleşir ve logo o noktada görünür.
        // Faydası: logo internetten çekilmez; Gmail'in "resimleri göster" uyarısına takılmaz, localhost'ta da çalışır.
        MimeEntity logo = bodyBuilder.LinkedResources.Add("atria-logo.png", LogoBytes, new ContentType("image", "png"));
        logo.ContentId = EmailTemplates.LogoContentId;

        // Bu satır LinkedResources'tan SONRA olmalı: e-postanın gövdesi burada, eklenen logoyla birlikte paketlenir.
        message.Body = bodyBuilder.ToMessageBody();

        // 2) SMTP sunucusuna bağlan, giriş yap, gönder, bağlantıyı kapat
        using var client = new MailKitSmtpClient();

        // StartTls: bağlantı şifreli hale getirilir (587 portu). Şifre ve e-posta içeriği ağda açık gitmez.
        await client.ConnectAsync(options.Host, options.Port, SecureSocketOptions.StartTls, cancellationToken);
        await client.AuthenticateAsync(options.UserName, options.Password, cancellationToken);
        await client.SendAsync(message, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }

    // Logoyu DLL'in içinden okur.
    // GetManifestResourceStream: csproj'da EmbeddedResource olarak işaretlenen dosyayı adıyla açar.
    // Bulamazsa null döner; o zaman uygulama açılırken açık bir hata veriyoruz ki logo sessizce kaybolmasın.
    private static byte[] LoadLogo()
    {
        using Stream? stream = typeof(SmtpEmailService).Assembly.GetManifestResourceStream(LogoResourceName);

        if (stream is null)
        {
            throw new InvalidOperationException(
                $"E-posta logosu bulunamadı: '{LogoResourceName}'. csproj'daki EmbeddedResource satırını kontrol edin.");
        }

        using var memoryStream = new MemoryStream();
        stream.CopyTo(memoryStream);
        return memoryStream.ToArray();
    }

    public async Task SendTemporaryPasswordResetAsync(LoginCredentialsEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.TemporaryPasswordReset(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, email.FullName, subject, htmlBody, textBody, cancellationToken);
    }

    // ---------- İZİN E-POSTALARI ----------
    // Bu metotları handler'lar doğrudan ÇAĞIRMAZ; Hangfire işçisi kuyruktan alıp çağırır.
    // Burada hata fırlarsa (SMTP kapalı gibi) Hangfire işi "başarısız" işaretler ve bir süre sonra tekrar dener.

    public async Task SendLeaveApprovalRequestedAsync(LeaveEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.LeaveApprovalRequested(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, email.ToName, subject, htmlBody, textBody, cancellationToken);
    }

    public async Task SendLeaveForwardedToHumanResourcesAsync(LeaveEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.LeaveForwardedToHumanResources(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, email.ToName, subject, htmlBody, textBody, cancellationToken);
    }


    // ---------- GÜVENLİK E-POSTALARI ----------

    public async Task SendAccountLockedAsync(AccountLockedEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.AccountLocked(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, email.ToName, subject, htmlBody, textBody, cancellationToken);
    }

    public async Task SendLoginCodeFailedAsync(LoginCodeFailedEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.LoginCodeFailed(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, email.ToName, subject, htmlBody, textBody, cancellationToken);
    }

    public async Task SendBackupCodeUsedAsync(BackupCodeUsedEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.BackupCodeUsed(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, email.ToName, subject, htmlBody, textBody, cancellationToken);
    }

    public async Task SendAccountSecuredAsync(AccountSecuredEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.AccountSecured(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, email.ToName, subject, htmlBody, textBody, cancellationToken);
    }

    public async Task SendPhoneNumberChangedAsync(ContactChangedEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.PhoneNumberChanged(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, email.ToName, subject, htmlBody, textBody, cancellationToken);
    }

    public async Task SendPhoneNumberChangeScheduledAsync(ContactChangedEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.PhoneNumberChangeScheduled(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, email.ToName, subject, htmlBody, textBody, cancellationToken);
    }

    public async Task SendEmailAddressChangedAsync(ContactChangedEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.EmailAddressChanged(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, email.ToName, subject, htmlBody, textBody, cancellationToken);
    }

    public async Task SendEmailAddressAddedAsync(ContactChangedEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.EmailAddressAdded(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, email.ToName, subject, htmlBody, textBody, cancellationToken);
    }

    public async Task SendPasswordResetAsync(PasswordChangedEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.PasswordReset(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, email.ToName, subject, htmlBody, textBody, cancellationToken);
    }


    public async Task SendPasswordChangedAsync(PasswordChangedEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.PasswordChanged(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, email.ToName, subject, htmlBody, textBody, cancellationToken);
    }


    public async Task SendVerificationCodeAsync(VerificationCodeEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.VerificationCode(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, email.ToName, subject, htmlBody, textBody, cancellationToken);
    }

    public async Task SendSelfEmailChangedAsync(SelfContactChangedEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.SelfEmailChanged(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, email.ToName, subject, htmlBody, textBody, cancellationToken);
    }


    public async Task SendCompanySuspendedAsync(CompanySuspendedEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.CompanySuspended(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, email.ToName, subject, htmlBody, textBody, cancellationToken);
    }

    public async Task SendSubscriptionExpiringAsync(SubscriptionExpiringEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.SubscriptionExpiring(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, email.ToName, subject, htmlBody, textBody, cancellationToken);
    }

    public async Task SendServiceAlertAsync(ServiceAlertEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.ServiceAlert(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, EmailTemplates.PlatformOwnerName, subject, htmlBody, textBody, cancellationToken);
    }

    public async Task SendSecurityAlertAsync(SecurityAlertEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.SecurityAlert(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, EmailTemplates.PlatformOwnerName, subject, htmlBody, textBody, cancellationToken);
    }

    public async Task SendAiAlertAsync(AiAlertEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.AiAlert(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, EmailTemplates.PlatformOwnerName, subject, htmlBody, textBody, cancellationToken);
    }

    public async Task SendAiLimitAsync(AiLimitEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.AiLimit(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, EmailTemplates.PlatformOwnerName, subject, htmlBody, textBody, cancellationToken);
    }

    // Destek talepleri (D2)
    public async Task SendSupportWaitingAsync(SupportWaitingEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.SupportWaiting(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, EmailTemplates.PlatformOwnerName, subject, htmlBody, textBody, cancellationToken);
    }

    public async Task SendSupportUpdatedAsync(SupportUpdatedEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.SupportUpdated(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, email.ToName, subject, htmlBody, textBody, cancellationToken);
    }

    public async Task SendSupportAnswerAsync(SupportAnswerEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.SupportAnswer(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, email.ToName, subject, htmlBody, textBody, cancellationToken);
    }

    public async Task SendSelfPhoneChangedAsync(SelfContactChangedEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.SelfPhoneChanged(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, email.ToName, subject, htmlBody, textBody, cancellationToken);
    }

    public async Task SendLeaveApprovedAsync(LeaveEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.LeaveApproved(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, email.ToName, subject, htmlBody, textBody, cancellationToken);
    }

    public async Task SendTeamLeaveApprovedAsync(LeaveEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.TeamLeaveApproved(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, email.ToName, subject, htmlBody, textBody, cancellationToken);
    }

    public async Task SendLeaveRejectedAsync(LeaveEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.LeaveRejected(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, email.ToName, subject, htmlBody, textBody, cancellationToken);
    }

    public async Task SendLeaveCancelledToApproversAsync(LeaveEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.LeaveCancelledToApprovers(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, email.ToName, subject, htmlBody, textBody, cancellationToken);
    }

    public async Task SendLeaveCancelledByHumanResourcesAsync(LeaveEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.LeaveCancelledByHumanResources(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, email.ToName, subject, htmlBody, textBody, cancellationToken);
    }

    public async Task SendLeaveShortenedAsync(LeaveEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.LeaveShortened(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, email.ToName, subject, htmlBody, textBody, cancellationToken);
    }

    // Bakiye e-postaları
    public async Task SendLeaveBalanceAdjustedAsync(LeaveBalanceEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.LeaveBalanceAdjusted(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, email.ToName, subject, htmlBody, textBody, cancellationToken);
    }

    public async Task SendLeaveEntitlementChangedAsync(LeaveBalanceEmail email, CancellationToken cancellationToken = default)
    {
        var (subject, htmlBody, textBody) = EmailTemplates.LeaveEntitlementChanged(email, emailOptions.Value.AppUrl);
        await SendAsync(email.ToEmail, email.ToName, subject, htmlBody, textBody, cancellationToken);
    }

}