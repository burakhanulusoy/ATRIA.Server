# Güvenlik

Bu belge alınan önlemleri anlatır. Açık bildirmek için [SECURITY.md](../SECURITY.md) dosyasına bakınız.

- [Giriş](#giriş)
- [Oturum](#oturum)
- [Yetki](#yetki)
- [Hız sınırları](#hız-sınırları)
- [Şifreleme](#şifreleme)
- [Dosyalar](#dosyalar)
- [Değiştirilemeyen işlem kaydı](#değiştirilemeyen-işlem-kaydı)
- [Kişisel veri ve saklama süreleri](#kişisel-veri-ve-saklama-süreleri)
- [Yanlış ayarla açılmama](#yanlış-ayarla-açılmama)
- [Canlıya çıkmadan yapılacaklar](#canlıya-çıkmadan-yapılacaklar)

## Giriş

```mermaid
flowchart LR
    A["Bot kontrolü<br/>Turnstile"] --> B["Şirket kodu,<br/>kullanıcı adı, şifre"]
    B --> C["Giriş bileti<br/>10 dakika"]
    C --> D["SMS ya da e-posta kodu<br/>6 hane, 3 dakika"]
    D --> E["Token"]
    B -. "güvenilen cihaz, 30 gün" .-> E
```

- Kendi kendine kayıt yoktur. Şirketi uygulama sahibi kurar, çalışanları müdür ya da insan kaynakları ekler. Geçici şifre ilk girişte değiştirilir.
- Kod doğrulanmadan token verilmez. Kodun kendisi değil HMAC özeti saklanır; 5 yanlış denemede geçersiz olur.
- 5 yanlış şifrede hesap 15 dakika kilitlenir ve kişiye haber verilir.
- "Şifremi unuttum" hesap olsa da olmasa da aynı cevabı benzer sürede verir (**user enumeration** önlemi).
- E-posta ve telefon, diğer kanala gelen kodla değiştirilir. Biri değişince diğeri 24 saat değiştirilemez.
- Güvenlik e-postalarındaki "Bu işlemi ben yapmadım" bağlantısı hesabı güvenliğe alır ve bütün oturumları kapatır.

## Oturum

| Parça | Davranış |
|---|---|
| Access token (JWT) | Kısa ömürlüdür, `Authorization` başlığında taşınır |
| Refresh token | Veritabanında sadece özeti durur, her kullanımda yenilenir (**rotation**) |
| Kullanılmış refresh token | Tekrar gelirse çalınmış sayılır: kişinin bütün oturumları kapanır, kritik uyarı düşer |
| Güvenlik damgası | Token damganın özetini taşır. Şifre değişince ya da hesap kapanınca damga değişir, eski token geçersiz olur |

Damga kontrolü her istekte yapılır; güncel değer bir dakika ortak bellekte tutulduğu için her istekte veritabanına gidilmez: [`SessionStampValidator`](../Infrastructure/ATRIA.Infrastructure/Services/Auth/SessionStampValidator.cs). Açık SignalR bağlantılarında da aynı kontrol çalışır.

## Yetki

Varsayılan kural kapalıdır: açıkça izin verilmeyen her uç nokta giriş ister. Girişsiz açık uçların listesi [`OpenEndpointTests`](../Tests/ATRIA.IntegrationTests/Security/OpenEndpointTests.cs) ile sabitlenmiştir; yeni bir uç yanlışlıkla açılırsa test kalır.

| Bilgi | Kim görür? |
|---|---|
| Özel mesaj | Sadece yazışan iki kişi |
| Gizli toplantı | Sürerken davetliler, bittikten sonra müdür. Diğerleri 404 alır |
| Özlük belgesi | Kişinin kendisi, insan kaynakları ve müdür |
| Kişisel rapor | Kişinin kendisi, departman yöneticisi ve müdür |
| Gün içindeki akış | Sadece kişinin kendisi |
| İşlem kaydı | Müdür |
| Şirketin içeriği | Sadece o şirket. Uygulama sahibi sayıları görür, içeriği göremez |

## Hız sınırları

Sayaçlar Redis'te ortaktır, iki API birlikte sayar.

| Uç | Sınır (dakikada) |
|---|---|
| Giriş | IP başına 10 |
| Oturum yenileme, ilk şifre | IP başına 20 |
| Doğrulama kodu isteme | IP başına 5 |
| Girişsiz destek formu | IP başına 3 |
| Diğer bütün uçlar | Kişi başına 300 |

Doğrulama kodunda ek sınır vardır: hesap başına saatte 5, günde 10. Aynı adresten 10 dakikada 3 ya da daha çok hesaba kod istenirse kritik uyarı düşer.

API gerçek IP adresini sadece `TrustedProxies` ayarındaki ağdan kabul eder. Dışarıdan gönderilen sahte `X-Forwarded-For` başlığını Gateway ezer.

## Şifreleme

| Veri | Yöntem |
|---|---|
| Şifre | ASP.NET Core Identity özeti. Geri çevrilemez |
| Özel mesaj, destek yazışması, toplantı metni ve özeti, Asistan sohbeti, yapay zekâ anahtarı | AES-256-GCM |
| Doğrulama kodu | HMAC-SHA256 özeti |
| Refresh token, giriş bileti, güvenilen cihaz | SHA-256 özeti |

AES-GCM'de her kayıt için yeni bir nonce üretilir ve kaydın ait olduğu sohbetin kimliği mühre katılır; şifreli metin başka bir sohbete taşınırsa açılmaz. Anahtarın kimliği şifreli metnin başında durur, böylece anahtar değiştirilebilir: [`AesGcmMessageEncryptor`](../Infrastructure/ATRIA.Infrastructure/Services/Encryption/AesGcmMessageEncryptor.cs).

Bu **uçtan uca şifreleme değildir.** Anahtar sunucudadır; amaç, veritabanının tek başına sızması durumunda içeriğin okunamamasıdır. Kanal mesajları şifrelenmez, şirketin ortak yazışmasıdır.

## Dosyalar

- Dosyanın türü uzantısından değil ilk baytlarından anlaşılır.
- Depolar dışarıya kapalıdır, dosyalar süreli imzalı adresle açılır: özlük belgesi 5 dakika, sohbet dosyası 1 saat.
- Başkasının özlük belgesini açmak işlem kaydına düşer. Kayıt yazılamazsa adres verilmez.

## Değiştirilemeyen işlem kaydı

Kim, ne zaman, hangi adresten, neyi değiştirdi ya da görüntüledi? Kayıt eklendikten sonra değiştirilemez ve silinemez; bunu [`AuditInterceptor`](../Infrastructure/ATRIA.Persistence/Interceptors/AuditInterceptor.cs) kod düzeyinde engeller. T.C. kimlik numarası, telefon ve adres gibi alanlarda değer değil sadece alanın adı yazılır.

Teknik loglar ayrıdır. Loglara istek içeriği, sorgu değeri, şifre ve mesaj yazılmaz.

## Kişisel veri ve saklama süreleri

| Veri | Süre |
|---|---|
| Sohbet mesajları ve dosyaları | 5 yıl. Müdür 10 yıla kadar uzatabilir |
| Aktiflik kayıtları | 90 gün. Şirket ayarı: 30 ile 365 gün arası |
| Günlük rapor özetleri | 24 ay. Şirket ayarı: 12 ile 60 ay arası |
| İşlem kaydı | 24 ay. Şirket ayarı: 12 ile 60 ay arası |
| Bildirimler ve Asistan sohbeti | 90 gün |
| Kapanan destek talepleri | 2 yıl |
| Toplantı konuşma metni | Özet çıkınca silinir, en geç 24 saatte |
| Toplantı sesi | Hiç saklanmaz |

Süresi dolan kayıt işaretlenmez, gerçekten silinir. Aydınlatma metni ilk girişte gösterilir; metin değişince yeniden onay istenir.

Yapay zekâ özelliği açıldığında onay veren kişilerin sesi, toplantı metni ve özetleri ile Asistan'a sorulan sorular OpenAI'a gönderilir. Özel mesajlar, izinler, özlük belgeleri, raporlar ve gizli toplantılar gönderilmez. Sorularda geçen T.C. kimlik, kart ve IBAN numaraları gönderilmeden önce gizlenir.

## Yanlış ayarla açılmama

Geliştirme dışındaki bir ortamda aşağıdakilerden biri olursa uygulama **açılmaz**:

- Bot kontrolü ya da iki adımlı giriş kapalıysa
- SMS ya da yapay zekâ sağlayıcısı sahteyse
- Bot kontrolünde Cloudflare'in test anahtarı kullanılıyorsa

Doğrulama kodlarının anahtarı eksik ya da kısaysa uygulama hiçbir ortamda açılmaz. `/api/dev` uçları, test sayfaları ve API belgesi sadece geliştirme ortamında tanımlanır.

## Canlıya çıkmadan yapılacaklar

- HTTPS, HSTS ve alan adı
- Sırlar için secret manager
- Veritabanı yedeği ve geri yükleme denemesi
- Saklama süreleri, aydınlatma metni ve yurt dışına veri aktarımı için hukuki inceleme
- Bağımsız güvenlik testi