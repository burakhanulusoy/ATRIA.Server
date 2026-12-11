using ATRIA.Application.Contracts.Infrastructure;
using System.Net;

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

    // ================== GEÇİCİ ŞİFRE YENİLENDİ (YENİ) ==================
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