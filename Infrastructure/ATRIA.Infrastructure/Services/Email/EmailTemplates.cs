using ATRIA.Application.Contracts.Infrastructure;
using System.Net;
using System.Text;

namespace ATRIA.Infrastructure.Services.Email;

// E-posta şablonları. Hepsi aynı kurumsal çerçeveyi (Layout) kullanır.
//
// $$"""...""" (raw string, iki dolar işareti): çok satırlı metin. İçinde CSS'in { } süslü parantezleri
// serbestçe yazılabilsin diye değişkenler ÇİFT süslü parantezle yazılır: {{değişken}}.
//
// GÜVENLİK: Kullanıcıdan gelen her değer (ad, şirket adı...) WebUtility.HtmlEncode ile kodlanır.
// Böylece biri adına "<script>" yazsa bile e-postada düz metin olarak görünür, HTML olarak çalışmaz.
//
// NEDEN TABLO? E-posta programları (özellikle Outlook) flex/grid gibi modern CSS'i desteklemez.
// Her yerde aynı görünen tek yol: tablo ile yerleşim + satır içi (inline) stil.
public static class EmailTemplates
{
    // Logonun e-posta içindeki kimliği. HTML'de <img src="cid:atria-logo"> diye çağrılır;
    // SmtpEmailService logoyu e-postaya gömerken aynı kimliği verir. İkisi eşleşmezse logo görünmez.
    public const string LogoContentId = "atria-logo";

    // Kurumsal yazı tipi sırası: her cihazda bulunan yazı tipleri (Windows, Android, Apple, yedek).
    private const string FontStack = "'Segoe UI', Roboto, 'Helvetica Neue', Arial, sans-serif";
    private const string MonoFont = "Consolas, 'Courier New', monospace";

    // Renkler (onaylı tasarımlardaki renkler)
    private const string Navy = "#3443C9";          // Üst çizgi, düğme, bağlantılar
    private const string Heading = "#101828";       // Başlıklar ve önemli değerler
    private const string TextColor = "#344054";     // Normal metin
    private const string LabelColor = "#667085";    // Etiketler (Şirket kodu, Kullanıcı adı...)
    private const string FooterColor = "#98A2B3";   // Alt bilgi
    private const string Border = "#E4E7EC";
    private const string PageBackground = "#F3F4F6";
    private const string TableHeaderBackground = "#F9FAFB";

    // ================== HESAP AÇILDI ==================
    public static (string Subject, string HtmlBody, string TextBody) AccountCreated(LoginCredentialsEmail email, string appUrl)
    {
        return CredentialsEmail(
            email,
            appUrl,
            subject: "Atria hesabınız hazır",
            heading: "Atria hesabınız hazır",
            intro: $"{email.CompanyName} için Atria hesabınız açıldı. Giriş bilgileriniz:",
            preheader: "Atria hesabınız açıldı. Giriş bilgileriniz bu e-postada.");
    }

    // ================== GEÇİCİ ŞİFRE YENİLENDİ ==================
    public static (string Subject, string HtmlBody, string TextBody) TemporaryPasswordReset(LoginCredentialsEmail email, string appUrl)
    {
        return CredentialsEmail(
            email,
            appUrl,
            subject: "Atria geçici şifreniz yenilendi",
            heading: "Geçici şifreniz yenilendi",
            intro: $"{email.CompanyName} için Atria hesabınızın geçici şifresi yenilendi. Önceki geçici şifre artık geçersizdir. Giriş bilgileriniz:",
            preheader: "Yeni geçici şifreniz bu e-postada.");
    }

    // ================== ORTAK: GİRİŞ BİLGİLERİ E-POSTASI ==================
    // İki e-postanın sadece konusu, başlığı ve giriş cümlesi farklı; geri kalanı aynı.
    // Ortak gövde tek yerde: tasarım değişirse ikisi birlikte değişir.
    private static (string Subject, string HtmlBody, string TextBody) CredentialsEmail(
        LoginCredentialsEmail email, string appUrl, string subject, string heading, string intro, string preheader)
    {
        // Kullanıcıdan gelen bütün değerler HTML'e girmeden önce kodlanır (giriş cümlesi şirket adını içeriyor)
        string encodedHeading = WebUtility.HtmlEncode(heading);
        string encodedIntro = WebUtility.HtmlEncode(intro);
        string fullName = WebUtility.HtmlEncode(email.FullName);
        string companyName = WebUtility.HtmlEncode(email.CompanyName);
        string companyCode = WebUtility.HtmlEncode(email.CompanyCode);
        string loginName = WebUtility.HtmlEncode(email.LoginName);
        string temporaryPassword = WebUtility.HtmlEncode(email.TemporaryPassword);
        string loginUrl = WebUtility.HtmlEncode(appUrl);

        string content = $$"""
            <h1 style="margin:0 0 20px;font-family:{{FontStack}};font-size:22px;line-height:30px;font-weight:600;color:{{Heading}};">
              {{encodedHeading}}
            </h1>
            <p style="margin:0 0 14px;">Merhaba {{fullName}},</p>
            <p style="margin:0 0 28px;">{{encodedIntro}}</p>

            <!-- GİRİŞ BİLGİLERİ TABLOSU: başlık satırı + 3 bilgi satırı -->
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="border:1px solid {{Border}};">
              <tr>
                <td colspan="2" style="padding:12px 20px;background-color:{{TableHeaderBackground}};border-bottom:1px solid {{Border}};
                                       font-family:{{FontStack}};font-size:12px;font-weight:600;letter-spacing:0.6px;
                                       text-transform:uppercase;color:#475467;">
                  Giriş bilgileri
                </td>
              </tr>
              {{InfoRow("Şirket kodu", companyCode, false, false)}}
              {{InfoRow("Kullanıcı adı", loginName, false, false)}}
              {{InfoRow("Geçici şifre", temporaryPassword, true, true)}}
            </table>

            <p style="margin:20px 0 32px;font-size:14px;line-height:22px;color:#475467;">
              <strong style="color:{{Heading}};">Önemli:</strong> Şifreniz geçicidir, ilk girişte değiştirmeniz gerekmektedir.
            </p>

            <!-- DÜĞME: Outlook'ta da düzgün görünsün diye tablo hücresinin içinde -->
            <table role="presentation" cellpadding="0" cellspacing="0">
              <tr>
                <td style="background-color:{{Navy}};border-radius:6px;">
                  <a href="{{loginUrl}}" target="_blank"
                     style="display:inline-block;padding:13px 32px;font-family:{{FontStack}};font-size:15px;font-weight:600;
                            color:#FFFFFF;text-decoration:none;border-radius:6px;">
                    Atria'ya giriş yap
                  </a>
                </td>
              </tr>
            </table>

            <!-- Düğme bazı programlarda çalışmazsa düz adres -->
            <p style="margin:20px 0 0;font-size:13px;line-height:20px;color:{{LabelColor}};">
              Düğme çalışmazsa bu adresi tarayıcınıza yapıştırın:<br>
              <a href="{{loginUrl}}" target="_blank" style="color:{{Navy}};">{{loginUrl}}</a>
            </p>

            <!-- İMZA -->
            <p style="margin:32px 0 0;padding-top:24px;border-top:1px solid {{Border}};">
              Saygılarımızla,<br>
              <strong style="color:{{Heading}};">Atria Ekibi</strong>
            </p>
            """;

        string footerNote =
            $"Bu e-posta {companyName} tarafından Atria üzerinden otomatik olarak gönderilmiştir; lütfen yanıtlamayın.<br>" +
            "Giriş bilgilerinizi kimseyle paylaşmayın. Şirketinizin yöneticisi veya insan kaynakları birimi şifrenizi asla sizden istemez.";

        string html = Layout(preheader, "Hesap bildirimi", content, footerNote);

        // Düz metin sürümü (HTML'siz). HtmlEncode YOK: düz metinde HTML çalışmaz.
        string text =
            $"Merhaba {email.FullName},\n\n" +
            $"{intro}\n\n" +
            $"Şirket kodu: {email.CompanyCode}\n" +
            $"Kullanıcı adı: {email.LoginName}\n" +
            $"Geçici şifre: {email.TemporaryPassword}\n\n" +
            "Önemli: Şifreniz geçicidir, ilk girişte değiştirmeniz gerekmektedir.\n\n" +
            $"Giriş adresi: {appUrl}\n\n" +
            "Saygılarımızla,\n" +
            "Atria Ekibi\n\n" +
            "Bu e-posta otomatik olarak gönderilmiştir; lütfen yanıtlamayın.";

        return (subject, html, text);
    }

    // Onaylayanlara: çalışan onaylı (başlamamış) iznini iptal etti
    public static (string Subject, string HtmlBody, string TextBody) LeaveCancelledToApprovers(LeaveEmail email, string appUrl)
    {
        var notes = new List<(string Label, string Value)>();
        AddNote(notes, "Çalışanın açıklaması", email.Note);

        return LeaveEmailBody(email, appUrl, new LeaveEmailContent(
            Subject: $"{email.EmployeeName} onaylı iznini iptal etti",
            Heading: "Onaylanan bir izin iptal edildi",
            Intro: $"{email.EmployeeName}, daha önce onaylanan izin talebini iptal etti. İzin takvimden kaldırıldı.",
            Preheader: $"{email.EmployeeName} · {email.DateRange}",
            Rows: LeaveRows(email, includeEmployee: true, actorLabel: null),
            Notes: notes,
            ButtonText: "İzin takvimini aç",
            ButtonPath: "/approvals"));
    }

    // Çalışana: İK başlamış iznini iptal etti
    public static (string Subject, string HtmlBody, string TextBody) LeaveCancelledByHumanResources(LeaveEmail email, string appUrl)
    {
        var notes = new List<(string Label, string Value)>();
        AddNote(notes, "İptal gerekçesi", email.Note);

        return LeaveEmailBody(email, appUrl, new LeaveEmailContent(
            Subject: "İzniniz iptal edildi",
            Heading: "İzniniz iptal edildi",
            Intro: "Aşağıdaki izniniz iptal edilmiştir ve takvimden kaldırılmıştır.",
            Preheader: "İptal gerekçesi bu e-postada.",
            Rows: LeaveRows(email, includeEmployee: false, actorLabel: "İptal eden"),
            Notes: notes,
            ButtonText: "Taleplerimi görüntüle",
            ButtonPath: "/leaves"));
    }

    // Çalışana: İK iznini kısalttı (tablodaki tarihler ve süre YENİ halidir)
    public static (string Subject, string HtmlBody, string TextBody) LeaveShortened(LeaveEmail email, string appUrl)
    {
        var notes = new List<(string Label, string Value)>();
        AddNote(notes, "Açıklama", email.Note);

        return LeaveEmailBody(email, appUrl, new LeaveEmailContent(
            Subject: "İzniniz kısaltıldı",
            Heading: "İzniniz kısaltıldı",
            Intro: "İzniniz kısaltılmıştır. Güncel tarihler ve süre aşağıdadır.",
            Preheader: $"Yeni tarihler: {email.DateRange}",
            Rows: LeaveRows(email, includeEmployee: false, actorLabel: "Kısaltan"),
            Notes: notes,
            ButtonText: "Taleplerimi görüntüle",
            ButtonPath: "/leaves"));
    }

    // ================== İZİN E-POSTALARI ==================
    // Beş e-posta da aynı gövdeyi (LeaveEmailBody) kullanır. Her biri sadece konusunu, başlığını, giriş cümlesini,
    // bilgi satırlarını, notlarını ve düğmesini belirler. Görünüm tek yerde: tasarım değişirse beşi birlikte değişir.
    // Düğme adresleri Angular sayfalarıdır: /approvals (İzin onayları), /leaves (İzinlerim).

    // Onaylayıcıya: yeni talep (alıcı yönetici ya da İK) veya yönetici onayından gelen talep (alıcı İK)
    public static (string Subject, string HtmlBody, string TextBody) LeaveApprovalRequested(LeaveEmail email, string appUrl)
    {
        // ActorName doluysa talep yönetici onayından geçmiş demektir
        string intro = email.ActorName is null
            ? $"{email.EmployeeName} yeni bir izin talebi gönderdi. Talep sizin onayınızı bekliyor."
            : $"{email.EmployeeName} adlı çalışanın izin talebi {email.ActorName} ({email.ActorRole}) tarafından onaylandı ve şimdi sizin onayınızı bekliyor.";

        var notes = new List<(string Label, string Value)>();
        AddNote(notes, "Çalışanın açıklaması", email.Reason);
        AddNote(notes, "Yönetici notu", email.Note);

        return LeaveEmailBody(email, appUrl, new LeaveEmailContent(
            Subject: $"Onayınızı bekleyen izin talebi: {email.EmployeeName}",
            Heading: "Onayınızı bekleyen bir izin talebi var",
            Intro: intro,
            Preheader: $"{email.EmployeeName} · {email.LeaveTypeName} · {email.DateRange}",
            Rows: LeaveRows(email, includeEmployee: true, actorLabel: null),
            Notes: notes,
            ButtonText: "Talebi incele",
            ButtonPath: "/approvals"));
    }

    // Çalışana: yönetici onayladı, talep İK'da
    public static (string Subject, string HtmlBody, string TextBody) LeaveForwardedToHumanResources(LeaveEmail email, string appUrl)
    {
        var notes = new List<(string Label, string Value)>();
        AddNote(notes, "Yönetici notu", email.Note);

        return LeaveEmailBody(email, appUrl, new LeaveEmailContent(
            Subject: "İzin talebiniz yönetici onayından geçti",
            Heading: "İzin talebiniz yönetici onayından geçti",
            Intro: $"{email.ActorName} ({email.ActorRole}) izin talebinizi onayladı. Talebiniz şimdi insan kaynaklarının onayını bekliyor.",
            Preheader: "Talebiniz şimdi insan kaynaklarının onayında.",
            Rows: LeaveRows(email, includeEmployee: false, actorLabel: "Onaylayan"),
            Notes: notes,
            ButtonText: "Taleplerimi görüntüle",
            ButtonPath: "/leaves"));
    }

    // Çalışana: izin kesinleşti
    public static (string Subject, string HtmlBody, string TextBody) LeaveApproved(LeaveEmail email, string appUrl)
    {
        var notes = new List<(string Label, string Value)>();
        AddNote(notes, "Onay notu", email.Note);

        return LeaveEmailBody(email, appUrl, new LeaveEmailContent(
            Subject: "İzniniz onaylanmıştır",
            Heading: "İzniniz onaylanmıştır",
            Intro: "Aşağıdaki izin talebiniz onaylanmış ve takvime işlenmiştir.",
            Preheader: $"{email.LeaveTypeName} · {email.DateRange}",
            Rows: LeaveRows(email, includeEmployee: false, actorLabel: "Onaylayan"),
            Notes: notes,
            ButtonText: "Taleplerimi görüntüle",
            ButtonPath: "/leaves"));
    }

    // Departman yöneticisine: ekibinden birinin izni kesinleşti (not ve açıklama gönderilmez, KVKK: gereken en az bilgi)
    public static (string Subject, string HtmlBody, string TextBody) TeamLeaveApproved(LeaveEmail email, string appUrl)
    {
        return LeaveEmailBody(email, appUrl, new LeaveEmailContent(
            Subject: $"Ekibinizden {email.EmployeeName} için izin onaylandı",
            Heading: "Ekibinizde kesinleşen bir izin var",
            Intro: $"{email.EmployeeName} adlı çalışanın izni insan kaynakları onayıyla kesinleşti ve takvime işlendi.",
            Preheader: $"{email.EmployeeName} · {email.DateRange}",
            Rows: LeaveRows(email, includeEmployee: true, actorLabel: null),
            Notes: [],
            ButtonText: "İzin takvimini aç",
            ButtonPath: "/approvals"));
    }

    // Çalışana: talep reddedildi (reddedenin adı, rolü ve gerekçe)
    public static (string Subject, string HtmlBody, string TextBody) LeaveRejected(LeaveEmail email, string appUrl)
    {
        var notes = new List<(string Label, string Value)>();
        AddNote(notes, "Ret gerekçesi", email.Note);

        return LeaveEmailBody(email, appUrl, new LeaveEmailContent(
            Subject: "İzin talebiniz reddedildi",
            Heading: "İzin talebiniz reddedildi",
            Intro: "Aşağıdaki izin talebiniz reddedilmiştir. Gerekçesi bu e-postada yer almaktadır.",
            Preheader: "Ret gerekçesi bu e-postada.",
            Rows: LeaveRows(email, includeEmployee: false, actorLabel: "Reddeden"),
            Notes: notes,
            ButtonText: "Taleplerimi görüntüle",
            ButtonPath: "/leaves"));
    }

    // ================== BAKİYE E-POSTALARI ==================

    // Çalışana: İK bakiyesinde tek seferlik düzeltme yaptı
    public static (string Subject, string HtmlBody, string TextBody) LeaveBalanceAdjusted(LeaveBalanceEmail email, string appUrl)
    {
        return NotificationEmailBody(email.ToName, email.CompanyName, appUrl, new LeaveEmailContent(
            Subject: "İzin bakiyeniz güncellendi",
            Heading: "İzin bakiyeniz güncellendi",
            Intro: $"{email.ActorName} ({email.ActorRole}), {email.YearText} yılı izin bakiyenizde bir düzeltme yaptı.",
            Preheader: $"Düzeltme: {email.ChangeText} · Güncel kalan: {email.ResultText}",
            Rows:
            [
                ("Yıl", email.YearText),
                ("Düzeltme", email.ChangeText),
                ("Güncel kalan", email.ResultText),
                ("Düzelten", $"{email.ActorName} · {email.ActorRole}")
            ],
            Notes: [("Gerekçe", email.Reason)],
            ButtonText: "İzin bakiyemi görüntüle",
            ButtonPath: "/leaves"));
    }

    // Çalışana: yıllık izin hakkı değişti (her yıl tekrar eden hak)
    public static (string Subject, string HtmlBody, string TextBody) LeaveEntitlementChanged(LeaveBalanceEmail email, string appUrl)
    {
        return NotificationEmailBody(email.ToName, email.CompanyName, appUrl, new LeaveEmailContent(
            Subject: "Yıllık izin hakkınız güncellendi",
            Heading: "Yıllık izin hakkınız güncellendi",
            Intro: $"{email.ActorName} ({email.ActorRole}) yıllık izin hakkınızı güncelledi.",
            Preheader: $"Yeni yıllık hakkınız: {email.ResultText}",
            Rows:
            [
                ("Değişiklik", email.ChangeText),
                ("Yeni yıllık hak", email.ResultText),
                ("Geçerli olduğu yıl", email.YearText),
                ("Değiştiren", $"{email.ActorName} · {email.ActorRole}")
            ],
            Notes: [("Gerekçe", email.Reason)],
            ButtonText: "İzin bakiyemi görüntüle",
            ButtonPath: "/leaves"));
    }

    // ================== GÜVENLİK E-POSTALARI ==================

    // Hesap sahibine: art arda hatalı şifre girildi, hesap geçici olarak kilitlendi.
    // Şifre ya da kod yazılmaz; sadece ne olduğu, ne zaman, nereden ve ne yapması gerektiği.
    public static (string Subject, string HtmlBody, string TextBody) AccountLocked(AccountLockedEmail email, string appUrl)
    {
        return NotificationEmailBody(email.ToName, email.CompanyName, appUrl, new LeaveEmailContent(
            Subject: "Hesabınız geçici olarak kilitlendi",
            Heading: "Hesabınız geçici olarak kilitlendi",
            Intro: $"Hesabınıza art arda {email.AttemptCountText} kez hatalı şifreyle giriş denendi. Güvenliğiniz için hesabınız {email.UnlocksAtText} saatine kadar kilitlendi.",
            Preheader: $"{email.LockedAtText} · {email.IpAddressText}",
            Rows:
            [
                ("Zaman", email.LockedAtText),
                ("Kilidin açılacağı saat", email.UnlocksAtText),
                ("IP adresi", email.IpAddressText),
                ("Cihaz", email.DeviceText)
            ],
            // Bilet varsa (P8) düğme "Bu işlemi ben yapmadım"; şifresini unutan kişi giriş ekranındaki "Şifremi unuttum"u kullanır.
            // Bilet yoksa düğme eskisi gibi sıfırlama ekranına götürür (Profilim P5).
            Notes: email.ReportLinkToken is null
                ? new List<(string Label, string Value)>
                {
                    ("Bu denemeler size ait değilse", "\"Şifremi unuttum\" ile şifrenizi yenileyin ve şirketinizin yöneticisine ya da İK'ya haber verin.")
                }
                : new List<(string Label, string Value)>
                {
                    ReportNote("Bu denemeler size ait değilse", email.ReportLinkToken),
                    ("Şifrenizi unuttuysanız", "Giriş ekranındaki \"Şifremi unuttum\" ile yeni şifrenizi belirleyin.")
                },
            ButtonText: email.ReportLinkToken is null ? "Şifremi unuttum" : ReportButtonLabel,
            ButtonPath: email.ReportLinkToken is null ? "/forgot-password" : ReportButtonPath(email.ReportLinkToken),
            TableTitle: "Giriş denemesi",
            Category: "Güvenlik bildirimi"));
    }


    // Hesap sahibine: girişte şifre doğruydu ama kod 5 kez yanlış girildi (iki adımlı giriş). Şifre başkasının elinde olabilir.
    public static (string Subject, string HtmlBody, string TextBody) LoginCodeFailed(LoginCodeFailedEmail email, string appUrl)
    {
        const string subject = "Şifreniz doğru girildi ama kod doğrulanamadı";

        return NotificationEmailBody(email.ToName, email.CompanyName, appUrl, new LeaveEmailContent(
            Subject: subject,
            Heading: subject,
            Intro: "Hesabınıza doğru şifreyle giriş denendi, ancak doğrulama kodu 5 kez yanlış girildi. Oturum açılmadı.",
            Preheader: $"{email.AttemptedAtText} · {email.IpAddressText}",
            Rows:
            [
                ("Zaman", email.AttemptedAtText),
                ("IP adresi", email.IpAddressText),
                ("Cihaz", email.DeviceText)
            ],
            Notes:
            [
                ReportNote("Bu deneme size ait değilse", email.ReportLinkToken),
                ("Siz denediyseniz", "Bir şey yapmanız gerekmez; giriş ekranından yeni kod isteyebilirsiniz.")
            ],
            ButtonText: ReportButtonText(email.ReportLinkToken),
            ButtonPath: ReportButtonPath(email.ReportLinkToken),
            TableTitle: "Giriş denemesi",
            Category: "Güvenlik bildirimi"));
    }

    // Uygulama sahibine: yedek kodla giriş yapıldı. "Bu işlemi ben yapmadım" düğmesi yok (hesabı açacak İK'sı yok);
    // onun yerine şifresini yenilemesi istenir: bütün oturumlar ve güvenilen cihazlar kapanır.
    public static (string Subject, string HtmlBody, string TextBody) BackupCodeUsed(BackupCodeUsedEmail email, string appUrl)
    {
        return NotificationEmailBody(email.ToName, "Atria", appUrl, new LeaveEmailContent(
            Subject: "Yedek kodla giriş yapıldı",
            Heading: "Yedek kodla giriş yapıldı",
            Intro: $"Atria yönetim hesabınıza yedek kodlarınızdan biriyle giriş yapıldı. Bu kod artık kullanılamaz; {email.RemainingText} kodunuz kaldı.",
            Preheader: $"{email.UsedAtText} · {email.IpAddressText}",
            Rows:
            [
                ("Zaman", email.UsedAtText),
                ("Kalan yedek kod", email.RemainingText),
                ("IP adresi", email.IpAddressText),
                ("Cihaz", email.DeviceText)
            ],
            Notes: [("Bu girişi siz yapmadıysanız", "\"Şifremi unuttum\" ile şifrenizi hemen yenileyin; bütün oturumlarınız kapanır. Ardından yedek kodlarınızı da yenileyin.")],
            ButtonText: "Şifremi unuttum",
            ButtonPath: "/forgot-password",
            TableTitle: "Giriş",
            Category: "Güvenlik bildirimi"));
    }

    // İK'lara ve müdüre: kişi "Bu işlemi ben yapmadım" ile hesabını güvenliğe aldı (Profilim P8).
    // Bildirim numarası kişinin İK ile görüşürken söyleyeceği numaradır (işlem kaydı numarası).
    public static (string Subject, string HtmlBody, string TextBody) AccountSecured(AccountSecuredEmail email, string appUrl)
    {
        string subject = $"{email.PersonName} hesabını güvenliğe aldı";


        // İK ve müdüre: çalışanın hesabını onlar açar
        string todo = "Kişiyle görüşüp kimliğini doğrulayın, gerekirse telefonunu ve e-postasını düzeltin, sonra Kişiler sayfasından geçici şifre gönderin. Geçici şifre hesabı açar.";
        string buttonText = "Kişiler'e git";
        string buttonPath = "/people";

        if (email.Audience == AccountSecuredAudience.StaffAboutManager)
        {
            todo = "Bir şey yapmanız gerekmiyor. Müdür hesabını Atria açar; o zamana kadar müdürün telefonu ve e-postası değiştirilemez.";
        }
        else if (email.Audience == AccountSecuredAudience.PlatformOwner)
        {
            todo = $"{email.CompanyName} şirketinin müdürüyle görüşüp kimliğini doğrulayın. E-postası şirket içinden değiştirilmiş olabilir; doğru adresini kendisine sorun, sonra Şirketler sayfasından hesabı açın.";
            buttonText = "Şirketler'e git";
            buttonPath = "/admin/companies";
        }

        return NotificationEmailBody(email.ToName, email.CompanyName, appUrl, new LeaveEmailContent(
            Subject: subject,
            Heading: subject,
             Intro: $"{email.PersonName}, \"{email.SourceTitle}\" e-postasındaki \"Bu işlemi ben yapmadım\" bağlantısıyla hesabını güvenliğe aldı. Bütün oturumları kapatıldı; giriş ve şifre sıfırlama hesap açılana kadar kapalı.",
            Preheader: $"Bildirim {email.ReportNumber} · {email.SecuredAtText}",
            Rows:
            [
                ("Kişi", email.PersonName),
                ("Bildirim numarası", email.ReportNumber),
                ("Zaman", email.SecuredAtText),
                ("Kaynak e-posta", email.SourceTitle),
                ("IP adresi", email.IpAddressText),
                ("Cihaz", email.DeviceText)
            ],
            Notes: [("Yapmanız gerekenler", todo)],
            ButtonText: buttonText,
            ButtonPath: buttonPath,
            TableTitle: "Bildirim",
            Category: "Güvenlik bildirimi"));
    }

    // Hesap sahibine: İK ya da müdür cep telefonu numarasını değiştirdi. Numaranın tamamı yazılmaz.
    public static (string Subject, string HtmlBody, string TextBody) PhoneNumberChanged(ContactChangedEmail email, string appUrl)
    {
        return ContactChangedBody(email, appUrl,
            subject: "Telefon numaranız değiştirildi",
            intro: $"{email.ActorName} ({email.ActorRole}), Atria hesabınızdaki cep telefonu numarasını değiştirdi. Hesabınızla ilgili doğrulama kodları bundan sonra yeni numaranıza gönderilir.",
            valueLabel: "Yeni numara");
    }

    // Müdüre: numarasını başkası değiştirdi, 24 saat sonra geçerli olacak. Bu sürede iptal edebilir.
    public static (string Subject, string HtmlBody, string TextBody) PhoneNumberChangeScheduled(ContactChangedEmail email, string appUrl)
    {
        return ContactChangedBody(email, appUrl,
            subject: "Telefon numaranız değiştirilecek",
            intro: $"{email.ActorName} ({email.ActorRole}), Atria hesabınızdaki cep telefonu numarasını değiştirmek istedi. Yeni numara {email.EffectiveAtText} tarihinde geçerli olacak; o zamana kadar doğrulama kodları şu anki numaranıza gelir. İstemiyorsanız Profilim sayfasından iptal edebilirsiniz.",
            valueLabel: "Yeni numara");
    }

    // ESKİ adrese: hesabın e-posta adresi değiştirildi. Bu adrese Atria'dan başka e-posta gelmeyecek.
    public static (string Subject, string HtmlBody, string TextBody) EmailAddressChanged(ContactChangedEmail email, string appUrl)
    {
        return ContactChangedBody(email, appUrl,
            subject: "E-posta adresiniz değiştirildi",
            intro: $"{email.ActorName} ({email.ActorRole}), Atria hesabınızın e-posta adresini değiştirdi. Atria bildirimleri bundan sonra yeni adrese gönderilir.",
            valueLabel: "Yeni adres");
    }

    // YENİ adrese: bu adres hesaba tanımlandı
    public static (string Subject, string HtmlBody, string TextBody) EmailAddressAdded(ContactChangedEmail email, string appUrl)
    {
        return ContactChangedBody(email, appUrl,
            subject: "Bu adres Atria hesabınıza tanımlandı",
            intro: $"{email.ActorName} ({email.ActorRole}), bu e-posta adresini {email.CompanyName} şirketindeki Atria hesabınıza tanımladı. Atria bildirimleri bundan sonra bu adrese gönderilir.",
            valueLabel: "E-posta adresi");
    }
    // Hesap sahibine: şifre "Şifremi unuttum" ile sıfırlandı. Şifre ya da kod yazılmaz; ne zaman, nereden.
    public static (string Subject, string HtmlBody, string TextBody) PasswordReset(PasswordChangedEmail email, string appUrl)
    {
        return NotificationEmailBody(email.ToName, email.CompanyName, appUrl, new LeaveEmailContent(
            Subject: "Şifreniz sıfırlandı",
            Heading: "Şifreniz sıfırlandı",
            Intro: "Atria hesabınızın şifresi \"Şifremi unuttum\" ile, telefonunuza gönderilen kod doğrulanarak sıfırlandı. Güvenliğiniz için bütün cihazlardaki oturumlarınız kapatıldı.",
            Preheader: $"{email.ChangedAtText} · {email.IpAddressText}",
            Rows:
            [
                ("Zaman", email.ChangedAtText),
                ("IP adresi", email.IpAddressText),
                ("Cihaz", email.DeviceText)
            ],
                        Notes: [ReportNote("Bu işlemi siz yapmadıysanız", email.ReportLinkToken)],
            ButtonText: ReportButtonText(email.ReportLinkToken),
            ButtonPath: ReportButtonPath(email.ReportLinkToken),
            TableTitle: "İşlem",
            Category: "Güvenlik bildirimi"));
    }

    // Hesap sahibine: şifre Profilim'den, mevcut şifre ve telefon koduyla değiştirildi. Şifre ya da kod yazılmaz.
    public static (string Subject, string HtmlBody, string TextBody) PasswordChanged(PasswordChangedEmail email, string appUrl)
    {
        return NotificationEmailBody(email.ToName, email.CompanyName, appUrl, new LeaveEmailContent(
            Subject: "Şifreniz değiştirildi",
            Heading: "Şifreniz değiştirildi",
            Intro: "Atria hesabınızın şifresi Profilim sayfasından, telefonunuza gönderilen kod doğrulanarak değiştirildi. İşlemin yapıldığı cihaz dışındaki bütün oturumlarınız kapatıldı.",
            Preheader: $"{email.ChangedAtText} · {email.IpAddressText}",
            Rows:
            [
                ("Zaman", email.ChangedAtText),
                ("IP adresi", email.IpAddressText),
                ("Cihaz", email.DeviceText)
            ],
                       Notes: [ReportNote("Bu işlemi siz yapmadıysanız", email.ReportLinkToken)],
            ButtonText: ReportButtonText(email.ReportLinkToken),
            ButtonPath: ReportButtonPath(email.ReportLinkToken),
            TableTitle: "İşlem",
            Category: "Güvenlik bildirimi"));
    }
    // Doğrulama kodu (P6 yeni adres, P7 telefon değişikliği). Kod konu satırına yazılmaz (bildirim önizlemesinde görünmesin).
    public static (string Subject, string HtmlBody, string TextBody) VerificationCode(VerificationCodeEmail email, string appUrl)
    {
        return NotificationEmailBody(email.ToName, email.CompanyName, appUrl, new LeaveEmailContent(
            Subject: "Atria doğrulama kodunuz",
            Heading: "Doğrulama kodunuz",
            Intro: $"Atria'da başlattığınız işlem için doğrulama kodunuz aşağıda. Kod {email.LifetimeMinutes} dakika geçerlidir.",
            Preheader: $"Kod {email.LifetimeMinutes} dakika geçerli. Kimseyle paylaşmayın.",
            Rows:
            [
                ("Kod", email.Code),
                ("İşlem", email.PurposeText),
                ("Geçerlilik", $"{email.LifetimeMinutes} dakika")
            ],
            Notes: [("Bu işlemi siz başlatmadıysanız", "Kodu kimseyle paylaşmayın; şifrenizi değiştirin ve şirketinizin İK birimine haber verin.")],
            ButtonText: "Atria'ya git",
            ButtonPath: "/",
            TableTitle: "Doğrulama",
            Category: "Güvenlik bildirimi"));
    }

    // ESKİ adrese: kişi e-posta adresini Profilim'den kendisi değiştirdi (telefon ve yeni adres koduyla). Yeni adres maskeli.
    public static (string Subject, string HtmlBody, string TextBody) SelfEmailChanged(SelfContactChangedEmail email, string appUrl)
    {
        return NotificationEmailBody(email.ToName, email.CompanyName, appUrl, new LeaveEmailContent(
            Subject: "E-posta adresiniz değiştirildi",
            Heading: "E-posta adresiniz değiştirildi",
            Intro: "Atria hesabınızın e-posta adresi Profilim sayfasından, telefonunuza ve yeni adrese gönderilen kodlar doğrulanarak değiştirildi. Atria bildirimleri bundan sonra yeni adrese gönderilir.",
            Preheader: $"Yeni adres: {email.NewValueText} · {email.ChangedAtText}",
            Rows:
            [
                ("Yeni adres", email.NewValueText),
                ("Zaman", email.ChangedAtText),
                ("IP adresi", email.IpAddressText),
                ("Cihaz", email.DeviceText)
            ],
                        Notes: [ReportNote("Bu işlemi siz yapmadıysanız", email.ReportLinkToken)],
            ButtonText: ReportButtonText(email.ReportLinkToken),
            ButtonPath: ReportButtonPath(email.ReportLinkToken),
            TableTitle: "Değişiklik",
            Category: "Güvenlik bildirimi"));
    }


    // Kayıtlı adrese: kişi cep telefonunu Profilim'den kendisi değiştirdi (e-posta ve yeni numara koduyla). Yeni numara maskeli.
    public static (string Subject, string HtmlBody, string TextBody) SelfPhoneChanged(SelfContactChangedEmail email, string appUrl)
    {
        return NotificationEmailBody(email.ToName, email.CompanyName, appUrl, new LeaveEmailContent(
            Subject: "Telefon numaranız değiştirildi",
            Heading: "Telefon numaranız değiştirildi",
            Intro: "Atria hesabınızın cep telefonu numarası Profilim sayfasından, e-postanıza ve yeni numaraya gönderilen kodlar doğrulanarak değiştirildi. Doğrulama kodları bundan sonra yeni numaraya gönderilir.",
            Preheader: $"Yeni numara: {email.NewValueText} · {email.ChangedAtText}",
            Rows:
            [
                ("Yeni numara", email.NewValueText),
                ("Zaman", email.ChangedAtText),
                ("IP adresi", email.IpAddressText),
                ("Cihaz", email.DeviceText)
            ],
            Notes: [ReportNote("Bu işlemi siz yapmadıysanız", email.ReportLinkToken)],
            ButtonText: ReportButtonText(email.ReportLinkToken),
            ButtonPath: ReportButtonPath(email.ReportLinkToken),
            TableTitle: "Değişiklik",
            Category: "Güvenlik bildirimi"));
    }

    // ---------- ABONELİK (uygulama sahibi O2) ----------

    // Şirketin müdürlerine: şirket askıya alındı (elle ya da ek süre bitince gece işi). Veriler silinmez.
    public static (string Subject, string HtmlBody, string TextBody) CompanySuspended(CompanySuspendedEmail email, string appUrl)
    {
        return NotificationEmailBody(email.ToName, email.CompanyName, appUrl, new LeaveEmailContent(
            Subject: "Şirketinizin Atria hesabı askıya alındı",
            Heading: "Şirketinizin Atria hesabı askıya alındı",
            Intro: $"{email.CompanyName} şirketinin Atria hesabı askıya alındı. Siz ve çalışanlarınız şu an giriş yapamazsınız. Verileriniz silinmedi.",
            Preheader: $"{email.ReasonText} · {email.SuspendedAtText}",
            Rows:
            [
                ("Neden", email.ReasonText),
                ("Zaman", email.SuspendedAtText)
            ],
            Notes: [("Hesabı yeniden açmak için", "Atria ile iletişime geçin. Sorun çözülünce hesap aynı verilerle açılır.")],
            ButtonText: "Atria'ya git",
            ButtonPath: "/",
            TableTitle: "Askıya alma",
            Category: "Abonelik bildirimi"));
    }

    // Şirketin müdürlerine: abonelik (ya da deneme) 7 gün sonra, yarın ya da bugün bitiyor (gece işi)
    public static (string Subject, string HtmlBody, string TextBody) SubscriptionExpiring(SubscriptionExpiringEmail email, string appUrl)
    {
        string subject = email.IsTrial
            ? $"Atria deneme süreniz {email.WhenText} bitiyor"
            : $"Atria aboneliğiniz {email.WhenText} bitiyor";
        string what = email.IsTrial ? "deneme süresi" : "aboneliği";

        return NotificationEmailBody(email.ToName, email.CompanyName, appUrl, new LeaveEmailContent(
            Subject: subject,
            Heading: subject,
            Intro: $"{email.CompanyName} şirketinin Atria {what} {email.EndDateText} tarihinde bitiyor. Bitişten sonra 7 gün ek süre var; yenilenmezse hesap {email.SuspendsOnText} tarihinde askıya alınır. Verileriniz silinmez.",
            Preheader: $"Bitiş: {email.EndDateText} · Askıya alınma: {email.SuspendsOnText}",
            Rows:
            [
                ("Paket", email.PlanText),
                ("Bitiş tarihi", email.EndDateText),
                ("Askıya alınma", email.SuspendsOnText)
            ],
            Notes: [("Devam etmek için", "Atria ile iletişime geçin. Abonelik yenilenince hiçbir şey değişmeden devam edersiniz.")],
            ButtonText: "Atria'ya git",
            ButtonPath: "/",
            TableTitle: "Abonelik",
            Category: "Abonelik bildirimi"));
    }

    // ---------- SİSTEM DURUMU (Yönetim paneli Y1) ----------

    // Veritabanı kapalıyken de gönderilir: uygulama sahibinin adı okunamaz, sabit hitap
    public const string PlatformOwnerName = "Atria yöneticisi";

    // Uygulama sahibine: bir servis cevap vermiyor ya da yeniden çalışıyor
    public static (string Subject, string HtmlBody, string TextBody) ServiceAlert(ServiceAlertEmail email, string appUrl)
    {
        string subject = email.IsRecovered
            ? $"Yeniden çalışıyor: {email.ServiceName}"
            : $"Cevap vermiyor: {email.ServiceName}";

        List<(string Label, string Value)> rows =
        [
            ("Servis", email.ServiceName),
            ("İlk hata", email.StartedAtText)
        ];

        if (email.EndedAtText is not null)
        {
            rows.Add(("Düzelme", email.EndedAtText));
        }

        rows.Add(("Süre", email.DurationText));
        rows.Add(("Hata", email.ErrorText));

        List<(string Label, string Value)> notes = [];
        if (!email.IsRecovered)
        {
            notes.Add(("Şimdi ne olacak", "Atria 5 dakikada bir kontrol etmeye devam ediyor. Servis düzelince size bir e-posta daha gelecek."));
        }

        return NotificationEmailBody(PlatformOwnerName, "Atria Yönetim paneli", appUrl, new LeaveEmailContent(
            Subject: subject,
            Heading: subject,
            Intro: email.IsRecovered
                ? $"{email.ServiceName} {email.DurationText} sonra yeniden cevap veriyor. Yapmanız gereken bir şey yok."
                : $"{email.ServiceName} üst üste iki kontrolde cevap vermedi. {email.ImpactText}",
            Preheader: $"{email.ServiceName} · {email.StartedAtText}",
            Rows: rows,
            Notes: notes,
            ButtonText: "Sistem durumunu aç",
            ButtonPath: "/admin/system-health",
            TableTitle: "Servis",
            Category: "Sistem uyarısı"));
    }

    // ---------- SALDIRI UYARISI (Yönetim paneli Y2) ----------

    // Uygulama sahibine: yoğun başarısız giriş, birden çok hesap denemesi, eski oturum anahtarı, şüpheli SMS kodu istekleri
    public static (string Subject, string HtmlBody, string TextBody) SecurityAlert(SecurityAlertEmail email, string appUrl)
    {
        List<(string Label, string Value)> rows =
        [
            ("Zaman", email.OccurredAtText),
            ("IP adresi", email.IpAddressText),
            ("Şirket", email.CompanyText)
        ];

        if (email.SummaryText is not null)
        {
            rows.Add(("Ayrıntı", email.SummaryText));
        }

        List<(string Label, string Value)> notes =
        [
            ("Atria ne yaptı", email.ProtectionText),
            ("Saldırı sürerse", "Aynı saldırı için saatte en fazla bir e-posta gelir. Güncel durumu Güvenlik sayfasında görebilirsiniz.")
        ];

        return NotificationEmailBody(PlatformOwnerName, "Atria Yönetim paneli", appUrl, new LeaveEmailContent(
            Subject: $"Güvenlik uyarısı: {email.Title}",
            Heading: email.Title,
            Intro: email.RuleText,
            Preheader: $"{email.IpAddressText} · {email.OccurredAtText}",
            Rows: rows,
            Notes: notes,
            ButtonText: "Güvenlik sayfasını aç",
            ButtonPath: "/admin/security",
            TableTitle: "Olay",
            Category: "Güvenlik uyarısı"));
    }

    // ---------- YAPAY ZEKÂ UYARISI ----------

    // Uygulama sahibine: yedek model devrede, bakiye bitti ya da yapay zekâ çalışmıyor
    public static (string Subject, string HtmlBody, string TextBody) AiAlert(AiAlertEmail email, string appUrl)
    {
        return NotificationEmailBody(PlatformOwnerName, "Atria Yönetim paneli", appUrl, new LeaveEmailContent(
            Subject: $"Yapay zekâ: {email.Title}",
            Heading: email.Title,
            Intro: email.IntroText,
            Preheader: $"{email.JobText} · {email.OccurredAtText}",
            Rows:
            [
                ("İş", email.JobText),
                ("Model", email.ModelText),
                ("Zaman", email.OccurredAtText)
            ],
            Notes: [("Şimdi ne olacak", email.WhatNowText)],
            ButtonText: "Yapay zekâ ayarlarını aç",
            ButtonPath: "/admin/ai-settings",
            TableTitle: "Olay",
            Category: "Yapay zekâ uyarısı"));
    }



    // Uygulama sahibine: şirket sınıra yaklaştı ya da doldurdu, harcama birden arttı, toplam sınır doldu
    public static (string Subject, string HtmlBody, string TextBody) AiLimit(AiLimitEmail email, string appUrl)
    {
        return NotificationEmailBody(PlatformOwnerName, "Atria Yönetim paneli", appUrl, new LeaveEmailContent(
            Subject: email.Title,
            Heading: email.Title,
            Intro: email.IntroText,
            Preheader: $"{email.SpentText} / {email.LimitText} · {email.OccurredAtText}",
            Rows:
            [
                ("Şirket", email.CompanyText),
                ("Bu ay harcanan", email.SpentText),
                ("Aylık sınır", email.LimitText),
                ("Zaman", email.OccurredAtText)
            ],
            Notes: [("Şimdi ne olacak", email.WhatNowText)],
            ButtonText: "Yapay zekâ masraflarını aç",
            ButtonPath: "/admin/ai-costs",
            TableTitle: "Harcama",
            Category: "Yapay zekâ uyarısı"));
    }

    // ---------- DESTEK TALEPLERİ (D2) ----------

    private const string SupportSenderName = "Atria Destek";

    // Uygulama sahibine: yeni talep ya da müşterinin cevabı. Mesajın içeriği bilerek yok.
    public static (string Subject, string HtmlBody, string TextBody) SupportWaiting(SupportWaitingEmail email, string appUrl)
    {
        string heading = email.IsNew
            ? (email.IsUrgent ? "Yeni acil destek talebi" : "Yeni destek talebi")
            : "Destek talebine cevap geldi";

        return NotificationEmailBody(PlatformOwnerName, "Atria Yönetim paneli", appUrl, new LeaveEmailContent(
            Subject: $"{heading}: {email.Title}",
            Heading: heading,
            Intro: $"“{email.Title}” talebi cevabınızı bekliyor. Mesajın içeriği e-postada yer almaz.",
            Preheader: $"{email.CompanyText} · {email.TopicText}",
            Rows:
            [
                ("Numara", email.Number),
                ("Şirket", email.CompanyText),
                ("Talebi açan", email.OpenerText),
                ("Konu", email.TopicText),
                ("Öncelik", email.IsUrgent ? "Acil" : "Normal"),
                ("Zaman", email.WrittenAtText)
            ],
            Notes: [],
            ButtonText: "Talebi aç",
            ButtonPath: $"/admin/support/{email.TicketId}",
            TableTitle: "Destek talebi",
            Category: SupportSenderName));
    }

    // Müdüre ya da İK'ya: talebi cevaplandı ve/ya çözüldü. Cevabın içeriği bilerek yok.
    public static (string Subject, string HtmlBody, string TextBody) SupportUpdated(SupportUpdatedEmail email, string appUrl)
    {
        var (heading, intro) = email switch
        {
            { HasReply: true, IsResolved: true } => ("Destek talebiniz cevaplandı ve çözüldü",
                $"“{email.Title}” talebinize cevap yazdık ve talebi çözüldü olarak işaretledik. Güvenliğiniz için cevabın içeriği e-postada yer almaz."),
            { HasReply: true } => ("Destek talebiniz cevaplandı",
                $"“{email.Title}” talebinize cevap yazdık. Güvenliğiniz için cevabın içeriği e-postada yer almaz."),
            { IsAutomatic: true } => ("Destek talebiniz çözüldü sayıldı",
                $"“{email.Title}” talebine 7 gündür cevap yazmadığınız için talebi çözülmüş saydık."),
            _ => ("Destek talebiniz çözüldü",
                $"“{email.Title}” talebinizi çözüldü olarak işaretledik.")
        };

        List<(string Label, string Value)> notes = [];
        AddNote(notes, "Sorun sürüyorsa", email.ReopensUntilText is null
            ? null
            : $"{email.ReopensUntilText} tarihine kadar talebe yazın, kendiliğinden yeniden açılır.");

        return NotificationEmailBody(email.ToName, SupportSenderName, appUrl, new LeaveEmailContent(
            Subject: $"{heading}: {email.Title}",
            Heading: heading,
            Intro: intro,
            Preheader: $"{email.Number} · {email.UpdatedAtText}",
            Rows:
            [
                ("Numara", email.Number),
                ("Zaman", email.UpdatedAtText)
            ],
            Notes: notes,
            ButtonText: email.HasReply ? "Cevabı oku" : "Talebi aç",
            ButtonPath: $"/support/{email.TicketId}",
            TableTitle: "Destek talebi",
            Category: SupportSenderName));
    }

    // Giriş yapamayan kişiye: cevabın metni. İçeri giremediği için burada yazılır.
    public static (string Subject, string HtmlBody, string TextBody) SupportAnswer(SupportAnswerEmail email, string appUrl)
    {
        return NotificationEmailBody(email.ToName, SupportSenderName, appUrl, new LeaveEmailContent(
            Subject: $"Destek talebinize cevabımız ({email.Number})",
            Heading: "Destek talebinize cevabımız",
            Intro: "Giriş sayfasındaki destek formundan bize yazmıştınız. Cevabımız aşağıda.",
            Preheader: $"{email.Number} · {email.AnsweredAtText}",
            Rows:
            [
                ("Numara", email.Number),
                ("Zaman", email.AnsweredAtText)
            ],
            Notes:
            [
                ("Cevabımız", email.AnswerText),
                ("Yeniden yazmak isterseniz", "Bu e-posta yanıtlanamaz. Giriş sayfasındaki Destek formunu yeniden doldurun. Atria sizden e-postayla şifre ya da T.C. kimlik numarası istemez.")
            ],
            ButtonText: "Atria'ya git",
            ButtonPath: "/",
            TableTitle: "Destek talebi",
            Category: SupportSenderName));
    }

    // ---------- "BU İŞLEMİ BEN YAPMADIM" DÜĞMESİ (Profilim P8) ----------
    // Güvenlik e-postalarında bilet varsa düğme onay sayfasına (/secure-account?token=...) götürür ve not bunu anlatır;
    // bilet yoksa (kapatılmış ya da güvenliğe alınmış hesap) eskisi gibi Atria'ya götürür.
    // Kararlar: proje notları, "Profilim P8 kararları (18 Aralık 2026)".
    private const string ReportButtonLabel = "Bu işlemi ben yapmadım";

    private static (string Label, string Value) ReportNote(string label, string? reportLinkToken)
    {
        return reportLinkToken is null
                       ? (label, "Giriş ekranındaki \"Şifremi unuttum\" ile şifrenizi hemen yenileyin. Bir şirkette çalışıyorsanız İK birimine ya da yöneticinize de haber verin.")
                       : (label, "Aşağıdaki \"Bu işlemi ben yapmadım\" düğmesine tıklayın. Hesabınızı hemen güvenliğe alır ve hesabınızı açacak kişilere haber veririz. Bağlantı 7 gün geçerlidir ve bir kez kullanılabilir.");
    }

    private static string ReportButtonText(string? reportLinkToken)
    {
        return reportLinkToken is null ? "Atria'ya git" : ReportButtonLabel;
    }

    // Bilet Base64Url (adres satırında güvenli); yine de kodlanır
    private static string ReportButtonPath(string? reportLinkToken)
    {
        return reportLinkToken is null ? "/" : "/secure-account?token=" + Uri.EscapeDataString(reportLinkToken);
    }

    // Telefon ve e-posta değişikliği e-postalarının ortak gövdesi: maskeli değer, zaman, değiştiren ve uyarı notu.
    // Bilet varsa (P8) düğme "Bu işlemi ben yapmadım"; yeni adrese giden "Bu adres tanımlandı" e-postasında bilet yok.
    private static (string Subject, string HtmlBody, string TextBody) ContactChangedBody(
        ContactChangedEmail email, string appUrl, string subject, string intro, string valueLabel)
    {
        return NotificationEmailBody(email.ToName, email.CompanyName, appUrl, new LeaveEmailContent(
            Subject: subject,
            Heading: subject,
            Intro: intro,
            Preheader: $"{valueLabel}: {email.NewValueText} · {email.ChangedAtText}",
            Rows:
            [
                (valueLabel, email.NewValueText),
                ("Zaman", email.ChangedAtText),
                ("Değiştiren", $"{email.ActorName} · {email.ActorRole}")
            ],
                       Notes: [ReportNote("Bu değişikliği siz istemediyseniz", email.ReportLinkToken)],
            ButtonText: ReportButtonText(email.ReportLinkToken),
            ButtonPath: ReportButtonPath(email.ReportLinkToken),
            TableTitle: "Değişiklik",
            Category: "Güvenlik bildirimi"));
    }


    // ================== İZİN: ORTAK PARÇALAR ==================

    // Bir izin e-postasının değişen kısımları. Sadece bu dosyanın içinde kullanılır (private).
    private sealed record LeaveEmailContent(
        string Subject,
        string Heading,
        string Intro,
        string Preheader,
        IReadOnlyList<(string Label, string Value)> Rows,    // "İzin bilgileri" tablosunun satırları
        IReadOnlyList<(string Label, string Value)> Notes,   // Tablonun altındaki not kutuları
               string ButtonText,
        string ButtonPath,
        string TableTitle = "İzin bilgileri",     // Bilgi tablosunun başlığı
        string Category = "İzin bildirimi");      // Logonun sağındaki etiket

    // Bilgi tablosunun satırları. actorLabel verilirse kararı veren de yazılır ("Reddeden: Gül Kara · İnsan Kaynakları").
    private static List<(string Label, string Value)> LeaveRows(LeaveEmail email, bool includeEmployee, string? actorLabel)
    {
        var rows = new List<(string Label, string Value)>();

        if (includeEmployee)
        {
            rows.Add(("Çalışan", email.EmployeeName));
        }

        rows.Add(("İzin türü", email.LeaveTypeName));
        rows.Add(("Tarihler", email.DateRange));
        rows.Add(("Süre", email.DaysText));

        if (actorLabel is not null && email.ActorName is not null)
        {
            rows.Add((actorLabel, $"{email.ActorName} · {email.ActorRole}"));
        }

        return rows;
    }

    // Boş not kutusu çizilmez
    private static void AddNote(List<(string Label, string Value)> notes, string label, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            notes.Add((label, value));
        }
    }

    // Bütün izin e-postalarının ortak gövdesi: selamlama, giriş, bilgi tablosu, notlar, düğme, imza.
    private static (string Subject, string HtmlBody, string TextBody) LeaveEmailBody(LeaveEmail email, string appUrl, LeaveEmailContent content)
    {
        return NotificationEmailBody(email.ToName, email.CompanyName, appUrl, content);
    }

    // Ortak gövde sadece alıcının adını ve şirket adını ister: izin e-postaları da bakiye e-postaları da kullanır.
    private static (string Subject, string HtmlBody, string TextBody) NotificationEmailBody(string recipientName, string recipientCompanyName, string appUrl, LeaveEmailContent content)
    {
        string url = appUrl.TrimEnd('/') + content.ButtonPath;

        // Kullanıcıdan gelen her değer HTML'e girmeden önce kodlanır (ad, açıklama, gerekçe...)
        string heading = WebUtility.HtmlEncode(content.Heading);
        string intro = WebUtility.HtmlEncode(content.Intro);
        string toName = WebUtility.HtmlEncode(recipientName);
        string companyName = WebUtility.HtmlEncode(recipientCompanyName);
        string buttonText = WebUtility.HtmlEncode(content.ButtonText);
        string tableTitle = WebUtility.HtmlEncode(content.TableTitle);
        string encodedUrl = WebUtility.HtmlEncode(url);

        // Bilgi satırları (etiketler sabit metin, değerler kodlanır)
        var rowsHtml = new StringBuilder();
        for (int i = 0; i < content.Rows.Count; i++)
        {
            bool isLast = i == content.Rows.Count - 1;
            rowsHtml.Append(InfoRow(content.Rows[i].Label, WebUtility.HtmlEncode(content.Rows[i].Value), false, isLast));
        }

        var notesHtml = new StringBuilder();
        foreach (var note in content.Notes)
        {
            notesHtml.Append(NoteBox(note.Label, note.Value));
        }

        string contentHtml = $$"""
            <h1 style="margin:0 0 20px;font-family:{{FontStack}};font-size:22px;line-height:30px;font-weight:600;color:{{Heading}};">
              {{heading}}
            </h1>
            <p style="margin:0 0 14px;">Merhaba {{toName}},</p>
            <p style="margin:0 0 28px;">{{intro}}</p>

            <!-- BİLGİ TABLOSU -->
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="border:1px solid {{Border}};">
              <tr>
                <td colspan="2" style="padding:12px 20px;background-color:{{TableHeaderBackground}};border-bottom:1px solid {{Border}};
                                       font-family:{{FontStack}};font-size:12px;font-weight:600;letter-spacing:0.6px;
                                       text-transform:uppercase;color:#475467;">
                 {{tableTitle}}
                </td>
              </tr>
              {{rowsHtml}}
            </table>

            {{notesHtml}}

            <!-- DÜĞME -->
            <table role="presentation" cellpadding="0" cellspacing="0" style="margin-top:32px;">
              <tr>
                <td style="background-color:{{Navy}};border-radius:6px;">
                  <a href="{{encodedUrl}}" target="_blank"
                     style="display:inline-block;padding:13px 32px;font-family:{{FontStack}};font-size:15px;font-weight:600;
                            color:#FFFFFF;text-decoration:none;border-radius:6px;">
                    {{buttonText}}
                  </a>
                </td>
              </tr>
            </table>

            <p style="margin:20px 0 0;font-size:13px;line-height:20px;color:{{LabelColor}};">
              Düğme çalışmazsa bu adresi tarayıcınıza yapıştırın:<br>
              <a href="{{encodedUrl}}" target="_blank" style="color:{{Navy}};">{{encodedUrl}}</a>
            </p>

            <!-- İMZA -->
            <p style="margin:32px 0 0;padding-top:24px;border-top:1px solid {{Border}};">
              Saygılarımızla,<br>
              <strong style="color:{{Heading}};">Atria Ekibi</strong>
            </p>
            """;

        string footerNote = $"Bu e-posta {companyName} tarafından Atria üzerinden otomatik olarak gönderilmiştir; lütfen yanıtlamayın.";

        string html = Layout(WebUtility.HtmlEncode(content.Preheader), WebUtility.HtmlEncode(content.Category), contentHtml, footerNote);

        // Düz metin sürümü (HTML'siz)
        var text = new StringBuilder();
        text.Append($"Merhaba {recipientName},\n\n");
        text.Append($"{content.Intro}\n\n");

        foreach (var row in content.Rows)
        {
            text.Append($"{row.Label}: {row.Value}\n");
        }

        foreach (var note in content.Notes)
        {
            text.Append($"\n{note.Label}:\n{note.Value}\n");
        }

        text.Append($"\n{content.ButtonText}: {url}\n\n");
        text.Append("Saygılarımızla,\nAtria Ekibi\n\n");
        text.Append("Bu e-posta otomatik olarak gönderilmiştir; lütfen yanıtlamayın.");

        return (content.Subject, html, text.ToString());
    }

    // Not kutusu (açıklama, yönetici notu, ret gerekçesi): solda lacivert çizgi, üstte küçük başlık.
    // Satır sonları korunur: kişi gerekçeyi birkaç satır yazdıysa e-postada da öyle görünür (\n → <br>).
    private static string NoteBox(string label, string value)
    {
        string encodedValue = WebUtility.HtmlEncode(value.Replace("\r\n", "\n")).Replace("\n", "<br>");

        return $$"""
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="margin-top:20px;">
              <tr>
                <td style="padding:16px 20px;background-color:{{TableHeaderBackground}};border-left:3px solid {{Navy}};
                           font-family:{{FontStack}};font-size:14px;line-height:22px;color:{{TextColor}};">
                  <div style="margin:0 0 6px;font-size:12px;font-weight:600;letter-spacing:0.6px;text-transform:uppercase;color:#475467;">{{label}}</div>
                  {{encodedValue}}
                </td>
              </tr>
            </table>
            """;
    }

    // ================== ORTAK ÇERÇEVE ==================
    // preheader: Gmail'de konu satırının yanında gri görünen önizleme metni (e-postanın içinde gizli durur).
    // category: logonun sağındaki küçük etiket ("Hesap bildirimi", ileride "Güvenlik bildirimi" gibi).
    private static string Layout(string preheader, string category, string contentHtml, string footerNote)
    {
        int year = DateTime.UtcNow.Year;

        return $$"""
            <!DOCTYPE html>
            <html lang="tr">
            <head>
              <meta charset="utf-8">
              <meta name="viewport" content="width=device-width, initial-scale=1">
              <title>Atria</title>
            </head>
            <body style="margin:0;padding:0;background-color:{{PageBackground}};">
              <div style="display:none;max-height:0;overflow:hidden;opacity:0;">{{preheader}}</div>

              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background-color:{{PageBackground}};">
                <tr>
                  <td align="center" style="padding:40px 16px;">

                    <!-- KART: üstte 4px lacivert çizgi -->
                    <table role="presentation" width="600" cellpadding="0" cellspacing="0"
                           style="width:100%;max-width:600px;background-color:#FFFFFF;border:1px solid {{Border}};border-top:4px solid {{Navy}};">

                      <!-- ÜST: solda logo, sağda kategori etiketi -->
                      <tr>
                        <td style="padding:28px 40px 24px;border-bottom:1px solid {{Border}};">
                          <table role="presentation" width="100%" cellpadding="0" cellspacing="0">
                            <tr>
                              <td>
                                <!-- cid: logo, e-postanın içine gömülü dosyadan gelir (SmtpEmailService ekler).
                                     width/height verilir ki logo yüklenmeden önce de yer ayrılsın, düzen kaymasın. -->
                                <img src="cid:{{LogoContentId}}" width="95" height="36" alt="Atria"
                                     style="display:block;border:0;outline:none;text-decoration:none;">
                              </td>
                              <td align="right" style="font-family:{{FontStack}};font-size:12px;letter-spacing:0.6px;
                                                       text-transform:uppercase;color:{{LabelColor}};">
                                {{category}}
                              </td>
                            </tr>
                          </table>
                        </td>
                      </tr>

                      <!-- İÇERİK -->
                      <tr>
                        <td style="padding:36px 40px 40px;font-family:{{FontStack}};font-size:15px;line-height:24px;color:{{TextColor}};">
                          {{contentHtml}}
                        </td>
                      </tr>
                    </table>

                    <!-- ALT BİLGİ: kartın dışında, ortalı -->
                    <table role="presentation" width="600" cellpadding="0" cellspacing="0" style="width:100%;max-width:600px;">
                      <tr>
                        <td align="center" style="padding:24px 40px 0;font-family:{{FontStack}};font-size:12px;line-height:18px;color:{{FooterColor}};">
                          {{footerNote}}<br><br>
                          © {{year}} Atria · Ofisiniz artık her yerde.
                        </td>
                      </tr>
                    </table>

                  </td>
                </tr>
              </table>
            </body>
            </html>
            """;
    }

    // Bilgi tablosundaki bir satır: solda etiket, sağda değer.
    // monospace: şifre gibi değerlerde I/l ve 0/O karışmasın diye eşit genişlikli yazı tipi.
    // isLast: son satırın altına çizgi çekilmez (tablonun kendi çerçevesi var).
    private static string InfoRow(string label, string value, bool monospace, bool isLast)
    {
        string valueFont = monospace ? MonoFont : FontStack;
        string valueSize = monospace ? "16px" : "15px";
        string bottomBorder = isLast ? "none" : $"1px solid {Border}";

        return $$"""
            <tr>
              <td style="padding:14px 20px;border-bottom:{{bottomBorder}};font-family:{{FontStack}};
                         font-size:14px;color:{{LabelColor}};width:42%;">{{label}}</td>
              <td style="padding:14px 20px;border-bottom:{{bottomBorder}};font-family:{{valueFont}};
                         font-size:{{valueSize}};font-weight:600;color:{{Heading}};">{{value}}</td>
            </tr>
            """;
    }
}