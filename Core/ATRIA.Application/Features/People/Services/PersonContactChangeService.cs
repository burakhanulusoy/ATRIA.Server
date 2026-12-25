using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Auth.Services;
using ATRIA.Application.Features.Notifications.Helpers;
using ATRIA.Application.Features.Notifications.Models;
using ATRIA.Application.Features.Notifications.Services;
using ATRIA.Application.Helpers;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using System.Globalization;

namespace ATRIA.Application.Features.People.Services;

// İK'nın (ya da müdürün) AÇILMIŞ bir hesapta telefon veya e-posta değiştirmesi.
// Taslakta çağrılmaz: orada bu iki alan sıradan kişisel bilgidir (people.personal_info_changed).
//
// Kullanım (UpdatePersonalInfoHandler):
//   1) PrepareAsync: zaman alanlarını doldurur, güvenlik kayıtlarını EKLER (kaydetmez), e-postaları ve bildirimleri hazırlar
//   2) handler kaydeder (UpdateAsync)
//   3) NotifyAsync: e-postalar ve bildirimler kayıttan SONRA gider; kayıt başarısızsa hiçbiri gitmez
//
// Kişinin kendi adresine giden iki e-postada (telefon değişti, eski adrese "e-posta değişti") "Bu işlemi ben yapmadım"
// bağlantısı var (P8); bilet de 1. adımda eklenir, handler'ın kaydıyla yazılır. Yeni adrese gidende bağlantı yok.
//
// MÜDÜR KORUMASI: müdürün numarasını başkası değiştirirse yeni numara 24 saat sonra geçerli olur (PendingPhoneChangeJob);
// telefon ve e-posta kaydı Kritik yazılır. Yoksa numarayı değiştiren kişi "Şifremi unuttum" ile müdürün hesabına girebilirdi.
//
// Kararlar: proje notları, "Profilim P1b kararları (18 Aralık 2026)" ve "İki adımlı giriş kararları (23 Aralık 2026)".
public class PersonContactChangeService(
    UserManager<AppUser> userManager,
    ICurrentUserService currentUser,
    IRepository<Company> companyRepository,
    IAuditLog auditLog,
    AuditPersonDescriber personDescriber,
    SuspiciousActivityLinks reportLinks,
    TrustedDeviceService trustedDevices,
    IAccountJobScheduler jobScheduler,
    IEmailQueue emailQueue,
    NotificationSender notifications)
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    private static readonly TimeSpan ManagerPhoneDelay = TimeSpan.FromHours(24);

    private const string EmailSentNote = "Gönderildi";
    private const string EmailSentToBothNote = "Eski ve yeni adrese gönderildi";

    public async Task<ContactChangeNotices> PrepareAsync(
        AppUser user, string? previousEmail, string? previousPhoneNumber, CancellationToken cancellationToken)
    {
        bool phoneChanged = user.PhoneNumber != previousPhoneNumber;

        // Sadece büyük-küçük harf farkı aynı posta kutusudur: değişiklik sayılmaz
        bool emailChanged = !string.Equals(previousEmail, user.Email, StringComparison.OrdinalIgnoreCase);

        // Müdürün bilgisini müdürün kendisi değil, başkası mı değiştiriyor?
        bool isProtectedManager = (phoneChanged || emailChanged)
            && currentUser.UserId != user.Id
            && await userManager.IsInRoleAsync(user, RoleNames.Manager);

        // Form yeniden kaydedildi ve aynı numara zaten bekliyor: süre baştan başlamaz, yeni kayıt ve e-posta olmaz
        if (phoneChanged && isProtectedManager && user.PhoneNumber == user.PendingPhoneNumber)
        {
            user.PhoneNumber = previousPhoneNumber;
            phoneChanged = false;
        }

        if (!phoneChanged && !emailChanged)
        {
            return ContactChangeNotices.None;
        }

        DateTime now = DateTime.UtcNow;
        bool isSelf = currentUser.UserId == user.Id;
        bool hasPendingPhone = false;
        ChangeContext context = await GetContextAsync(user, now, cancellationToken);
        var emails = new List<(ContactEmailKind Kind, ContactChangedEmail Email)>();
        var bellNotices = new List<(NotificationKind Kind, NotificationContent Content)>();

        if (phoneChanged && isProtectedManager)
        {
            // Numara hemen DEĞİŞMEZ: eskisi yerinde kalır, yenisi 24 saat bekler
            string newPhoneNumber = user.PhoneNumber!;
            DateTime effectiveAt = now + ManagerPhoneDelay;

            user.PhoneNumber = previousPhoneNumber;
            user.PendingPhoneNumber = newPhoneNumber;
            user.PendingPhoneEffectiveAt = effectiveAt;
            hasPendingPhone = true;
            bellNotices.Add((NotificationKind.PhoneChangeScheduled, PersonNotificationTexts.PhoneChangeScheduled(context.ActorName)));

            await auditLog.AddAsync(BuildEntry(AuditEvents.PhoneChangeScheduled, "Telefon", previousPhoneNumber, newPhoneNumber,
                user, context, EmailSentNote), cancellationToken);

            // E-posta da aynı anda değiştiyse uyarı ESKİ adrese gider: yeni adres müdürün olmayabilir
            string warningAddress = emailChanged && !string.IsNullOrWhiteSpace(previousEmail) ? previousEmail : user.Email!;
            IssuedLink? reportLink = reportLinks.TryIssue(user, "Telefon numaranız değiştirilecek", now);
            emails.Add((ContactEmailKind.PhoneChangeScheduled,
                BuildEmail(warningAddress, user, context, ContactMask.Phone(newPhoneNumber), reportLink) with
                {
                    EffectiveAtText = AppTimeZone.ToTurkeyTime(effectiveAt).ToString("d MMMM yyyy, HH:mm", Turkish)
                }));
        }
        else if (phoneChanged)
        {
            user.PhoneChangedAt = now;
            user.ClearPendingPhone();
            bellNotices.Add((NotificationKind.PhoneChanged, isSelf
                ? PersonNotificationTexts.PhoneChanged(user)
                : PersonNotificationTexts.PhoneChangedBy(context.ActorName)));

            await trustedDevices.RevokeAllAsync(user.Id, now, cancellationToken);   // Numarayı başkası değiştirdi: her cihazda kod yeniden sorulur

            await auditLog.AddAsync(BuildEntry(AuditEvents.PhoneChanged, "Telefon", previousPhoneNumber, user.PhoneNumber,
                user, context, EmailSentNote), cancellationToken);

            // E-posta da aynı anda değiştiyse bu e-posta YENİ adrese gider: orada bağlantı yok
            IssuedLink? reportLink = emailChanged ? null : reportLinks.TryIssue(user, "Telefon numaranız değiştirildi", now);
            emails.Add((ContactEmailKind.PhoneChanged,
                BuildEmail(user.Email!, user, context, ContactMask.Phone(user.PhoneNumber), reportLink)));
        }

        if (emailChanged)
        {
            user.EmailChangedAt = now;
            bellNotices.Add((NotificationKind.EmailChanged, isSelf
                ? PersonNotificationTexts.EmailChanged(user)
                : PersonNotificationTexts.EmailChangedBy(context.ActorName, isProtectedManager)));

            await auditLog.AddAsync(BuildEntry(AuditEvents.EmailChanged, "E-posta", previousEmail, user.Email,
                user, context, EmailSentToBothNote, isProtectedManager ? AuditSeverity.Critical : null), cancellationToken);

            string maskedEmail = ContactMask.Email(user.Email);
            if (!string.IsNullOrWhiteSpace(previousEmail))
            {
                IssuedLink? reportLink = reportLinks.TryIssue(user, "E-posta adresiniz değiştirildi", now);
                emails.Add((ContactEmailKind.EmailChanged, BuildEmail(previousEmail, user, context, maskedEmail, reportLink)));
            }

            emails.Add((ContactEmailKind.EmailAdded, BuildEmail(user.Email!, user, context, maskedEmail, reportLink: null)));
        }

        return new ContactChangeNotices(emails, bellNotices, hasPendingPhone);
    }

    // Hazırlananları gönderir, bekleyen numaranın işini zamanlar. Sadece değişiklik KAYDEDİLDİKTEN sonra çağrılır.
    public async Task NotifyAsync(AppUser user, ContactChangeNotices notices)
    {
        if (notices.HasPendingPhone)
        {
            jobScheduler.SchedulePendingPhoneChange(user.Id, ManagerPhoneDelay);
        }

        EnqueueEmails(notices.Emails);

        foreach (var (kind, content) in notices.BellNotices)
        {
            await notifications.SendAsync(user.CompanyId, user.Id, kind, content);
        }
    }

    private void EnqueueEmails(IReadOnlyList<(ContactEmailKind Kind, ContactChangedEmail Email)> emails)
    {
        foreach (var (kind, email) in emails)
        {
            // Expression içindeki değer yerel değişkenden okunur; Hangfire onu JSON olarak saklar
            ContactChangedEmail data = email;
            switch (kind)
            {
                case ContactEmailKind.PhoneChanged:
                    emailQueue.Enqueue(service => service.SendPhoneNumberChangedAsync(data, CancellationToken.None));
                    break;
                case ContactEmailKind.PhoneChangeScheduled:
                    emailQueue.Enqueue(service => service.SendPhoneNumberChangeScheduledAsync(data, CancellationToken.None));
                    break;
                case ContactEmailKind.EmailChanged:
                    emailQueue.Enqueue(service => service.SendEmailAddressChangedAsync(data, CancellationToken.None));
                    break;
                case ContactEmailKind.EmailAdded:
                    emailQueue.Enqueue(service => service.SendEmailAddressAddedAsync(data, CancellationToken.None));
                    break;
            }
        }
    }

    // Kayıtta değer yazılmaz (KVKK), sadece "Telefon değişti". Özette kimin rolüyle değiştirildiği yazar.
    private static AuditEntry BuildEntry(AuditEventDefinition auditEvent, string field, string? before, string? after,
        AppUser user, ChangeContext context, string emailNote, AuditSeverity? severity = null)
    {
        var changes = new AuditChangeList();
        changes.TrackHidden(field, before, after);

        return new AuditEntry
        {
            Event = auditEvent,
            TargetType = AuditTargetType.Person,
            TargetId = user.Id,
            TargetName = user.FullName,
            TargetDetail = context.PersonDetail,
            Summary = string.IsNullOrEmpty(context.ActorRole) ? "Değiştirildi" : $"{context.ActorRole} tarafından değiştirildi",
            Changes = changes.Items,
            Details = [new AuditLogDetail { Label = "E-posta bildirimi", Value = emailNote }],
            Severity = severity
        };
    }

    private static ContactChangedEmail BuildEmail(
        string toEmail, AppUser user, ChangeContext context, string newValueText, IssuedLink? reportLink)
    {
        return new ContactChangedEmail(
            ToEmail: toEmail,
            ToName: user.FullName,
            CompanyName: context.CompanyName,
            NewValueText: newValueText,
            ChangedAtText: context.ChangedAtText,
            ActorName: context.ActorName,
            ActorRole: context.ActorRole,
            ReportLinkToken: reportLink?.Value);
    }

    // Kayıt ve e-postaların ortak bilgileri: değiştiren kişi ve rolü, şirket adı, zaman, kişinin departmanı
    private async Task<ChangeContext> GetContextAsync(AppUser user, DateTime now, CancellationToken cancellationToken)
    {
        // FindByIdAsync aynı istekte yüklenmiş kullanıcıyı tekrar veritabanından çekmez
        AppUser actor = await userManager.FindByIdAsync(currentUser.UserId!.Value.ToString())
            ?? throw new InvalidOperationException($"İşlemi yapan kullanıcı bulunamadı: {currentUser.UserId}");

        // Atria'da her kişinin tek rolü var
        IList<string> roles = await userManager.GetRolesAsync(actor);

        Company? company = await companyRepository.GetByIdAsync(user.CompanyId!.Value);

        return new ChangeContext(
            ActorName: actor.FullName,
            ActorRole: DisplayNames.ForRole(roles.FirstOrDefault()),
            CompanyName: company?.Name ?? "Atria",
            ChangedAtText: AppTimeZone.ToTurkeyTime(now).ToString("d MMMM yyyy, HH:mm", Turkish),
            PersonDetail: await personDescriber.DescribeAsync(user));
    }

    private sealed record ChangeContext(string ActorName, string ActorRole, string CompanyName, string ChangedAtText, string? PersonDetail);
}

// Kaydedildikten sonra gidecek e-postalar ve bildirimler. Handler içini bilmez, sadece NotifyAsync'e geri verir.
public sealed class ContactChangeNotices
{
    public static readonly ContactChangeNotices None = new([], [], hasPendingPhone: false);

    internal ContactChangeNotices(
        IReadOnlyList<(ContactEmailKind Kind, ContactChangedEmail Email)> emails,
        IReadOnlyList<(NotificationKind Kind, NotificationContent Content)> bellNotices,
        bool hasPendingPhone)
    {
        Emails = emails;
        BellNotices = bellNotices;
        HasPendingPhone = hasPendingPhone;
    }

    internal IReadOnlyList<(ContactEmailKind Kind, ContactChangedEmail Email)> Emails { get; }
    internal IReadOnlyList<(NotificationKind Kind, NotificationContent Content)> BellNotices { get; }

    // Yeni numara 24 saat sonra geçerli olacak (müdür koruması)
    internal bool HasPendingPhone { get; }
}

internal enum ContactEmailKind
{
    PhoneChanged,           // Kişiye: "Telefon numaranız değiştirildi"
    PhoneChangeScheduled,   // Müdüre: "Telefon numaranız değiştirilecek" (24 saat sonra)
    EmailChanged,           // Eski adrese: "E-posta adresiniz değiştirildi"
    EmailAdded              // Yeni adrese: "Bu adres Atria hesabınıza tanımlandı"
}