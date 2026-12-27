# İşletim

Kurulum, ayarlar, zamanlanmış işler, izleme ve güncelleme. Docker ile ilk açılış [README](../README.md#çalıştırma) içindedir.

- [Docker ile günlük kullanım](#docker-ile-günlük-kullanım)
- [Visual Studio ile çalıştırma](#visual-studio-ile-çalıştırma)
- [Dışarıya açma (ngrok)](#dışarıya-açma-ngrok)
- [Ayarlar](#ayarlar)
- [Zamanlanmış işler](#zamanlanmış-işler)
- [Sistemi izleme](#sistemi-izleme)
- [Güncelleme](#güncelleme)
- [Sorun giderme](#sorun-giderme)

## Docker ile günlük kullanım

Komutlar ana klasörde çalıştırılır.

| İstenen | Komut |
|---|---|
| Aç | `docker compose up -d` |
| Kod değişti, yeni hâliyle aç | `docker compose up -d --build` |
| Durumu gör | `docker compose ps -a` |
| Kayıtları izle | `docker compose logs -f api-1` |
| Veritabanına bağlan | `docker compose exec postgres psql -U atria -d atria` |
| Kapat, veriler kalsın | `docker compose down` |
| Kapat ve veritabanını **sil** | `docker compose down -v` |

```mermaid
flowchart LR
    P["postgres"] --> M["migrate<br/>tabloları kurar, kapanır"] --> A1["api-1"] --> A2["api-2"] --> G["gateway<br/>localhost:8080"]
    R["redis"] --> A1
```

Dışarıya sadece Gateway (8080) ve LiveKit (7880, 7881, 7882/udp) açılır, ikisi de yalnızca bu bilgisayardan ulaşılabilir. `migrate` için `Exited (0)` görünmesi normaldir.

## Visual Studio ile çalıştırma

Geliştirme ve hata ayıklama için. Gerekenler: .NET 11 SDK, PostgreSQL 17, Docker.

1. **Ayarlar:** Visual Studio'da `ATRIA.API` projesine sağ tıklayıp **Manage User Secrets** seçin, [`secrets.example.json`](../secrets.example.json) içeriğini yapıştırıp doldurun.
2. **Redis ve LiveKit:** `deploy/redis` ve `deploy/livekit` klasörlerindeki `.env.example` dosyalarını `.env` adıyla kopyalayıp doldurun.
   ```powershell
   docker compose -f deploy/redis/docker-compose.yml up -d
   docker compose -f deploy/livekit/docker-compose.yml up -d
   ```
3. **Tablolar:**
   ```powershell
   dotnet run --project Presentation/ATRIA.API --launch-profile http -- --migrate
   ```
4. **Başlatma:** Visual Studio'da `https` profiliyle açın. API belgesi `https://localhost:7018/scalar` adresindedir.

İki API ve Gateway'i birlikte açmak için Visual Studio'daki API kapalıyken `.\scripts\start-dev.ps1` çalıştırılır. Adres `https://localhost:7200` olur.

`deploy/livekit` ile ana klasördeki Compose aynı kapıları kullanır, ikisi birlikte açılamaz. Geçiş için `docker stop atria-livekit` ve `docker compose down` yeterlidir.

## Dışarıya açma (ngrok)

Uygulamayı telefonda ya da başka bir bilgisayarda denemek içindir. ngrok, Gateway'in önüne geçici bir `https` adresi koyar. Canlı ortamın yerine geçmez.

| Atria nasıl açıldı? | Komut |
|---|---|
| `.\scripts\start-dev.ps1` | `ngrok http 5200` |
| `docker compose up -d` | `ngrok http 8080` |

**Görüntülü toplantı da denenecekse LiveKit Cloud gerekir.** ngrok web isteklerini taşır, görüntü ve sesi taşımaz; bilgisayardaki LiveKit'e dışarıdan ulaşılamaz.

1. User secrets'a LiveKit Cloud projesinin bilgilerini ekleyin:
   ```json
   "LiveKit:Cloud:Url": "wss://PROJE.livekit.cloud",
   "LiveKit:Cloud:ApiKey": "YAZ",
   "LiveKit:Cloud:ApiSecret": "YAZ"
   ```
2. LiveKit Cloud'u açıp Atria'yı yeniden başlatın. `start-dev.ps1` için user secrets'a `"LiveKit:UseCloud": true`, Docker için `.env` dosyasına `LIVEKIT_CLOUD=true` yazılır.
3. LiveKit panelinde **Automatically create rooms on participant join** ayarını kapatın. Odaları sadece API açmalıdır.
4. Panelde **Settings > Webhooks** bölümüne `https://NGROK-ADRESI/api/meetings/livekit-webhook` adresini ekleyin, imza için aynı API anahtarını seçin.

Açmadan önce:

- `Hangfire:AllowLocalRequests` ayarını `false` yapın. Panel o zaman bu bilgisayardan da giriş ister.
- Örnek hesapların hepsi aynı şifreyi kullanır. Şifreyi kimseyle paylaşmayın, deneyecek kişiye ayrı hesap açın.
- API belgesi ve `/dev` sayfaları geliştirme ortamında açıktır. Adresi sadece tanıdığınız kişilere verin.
- LiveKit Cloud açıkken görüntü ve ses LiveKit'in sunucularından geçer.

Deneme bitince ngrok'u kapatın ve LiveKit Cloud ayarını yeniden `false` yapın.

## Ayarlar

Okunma sırası: `appsettings.json`, `appsettings.Development.json`, user secrets, ortam değişkenleri. Sonra gelen öncekini ezer. Ortam değişkeninde iki nokta yerine iki alt çizgi yazılır: `Redis__Endpoint`.

**Sırlar.** Depoya hiçbir zaman yazılmaz.

| Ayar | Ne için? | Zorunlu mu? |
|---|---|---|
| `ConnectionStrings:PostgreSql` | Veritabanı bağlantısı | Evet |
| `JwtOptions:Key` | Token imzası | Evet |
| `VerificationCodes:HmacKey` | Doğrulama kodlarının özeti. 32 bayt, Base64 | Evet |
| `MessageEncryption:Keys` | Şifreli içerik. 32 bayt, Base64. **Kaybolursa şifreli içerik bir daha açılamaz** | Evet |
| `DevSeed:Password` | Örnek hesapların şifresi | Geliştirmede |
| `LiveKit:ApiSecret` | Toplantı bileti ve webhook imzası | Evet |
| `LiveKit:Cloud` | LiveKit Cloud adresi ve anahtarları (`Url`, `ApiKey`, `ApiSecret`) | `LiveKit:UseCloud` | `true` ise LiveKit Cloud kullanılır. Docker'da `.env` içindeki `LIVEKIT_CLOUD` | Seçime bağlı |
| `AwsS3`, `AzureBlobStorage` | Belge, sohbet dosyası ve fotoğraf deposu | Bölüm bulunmalı. Dosya işlemleri için gerçek değer gerekir |
| `Redis:Endpoint`, `Redis:Password` | Ortak bellek. Boşsa Redis kapalıdır | Birden çok API varsa evet |
| `EmailOptions` | SMTP hesabı | E-posta açıksa |
| `Sms:TurkeySms:ApiKey` | SMS sağlayıcısı | `Sms:Provider` `TurkeySms` ise |
| `Turnstile:SecretKey` | Bot kontrolü | `Turnstile:Enabled` `true` ise |

Yapay zekâ anahtarı ayar dosyasında durmaz; uygulama sahibi panelden girer, veritabanında şifreli saklanır.

**Davranış ayarları.**

| Ayar | Değerler | Geliştirme dışında |
|---|---|---|
| `TwoFactor:Enabled` | `true`, `false` | `true` olmalı |
| `Turnstile:Enabled` | `true`, `false` | `true` olmalı |
| `Sms:Provider` | `TurkeySms`, `Log` | `TurkeySms` olmalı |
| `Ai:Provider` | `OpenAi`, `Fake` | `OpenAi` olmalı |
| `EmailOptions:SendingDisabled` | `true` ise e-posta gönderilmez | `false` olmalı |
| `TrustedProxies` | Gerçek IP'yi bildirebilen ağlar, örneğin `172.30.0.100/32` | Sadece kendi Gateway'inizin adresi |
| `LiveKit:UseCloud` | `true` ise LiveKit Cloud kullanılır | Seçime bağlı |
| `Logs:SeqUrl` | Seq adresi. Boşsa sadece konsol ve dosya | Seçime bağlı |
| `SystemHealth:AlertEmail` | Kesinti ve saldırı uyarılarının gideceği adres | Doldurulmalı |

## Zamanlanmış işler

Saatler Türkiye saatidir. Liste kodda tek yerdedir: [`RecurringJobRegistration`](../Infrastructure/ATRIA.Infrastructure/Extensions/RecurringJobRegistration.cs).

| Zaman | İş |
|---|---|
| Her gece 00:00 | İzni başlayan ve bitenlerin durumunu yayınlar |
| Her gece 00:30 | Dünün aktiflik özetini çıkarır, süresi dolan kayıtları siler |
| Her gece 01:00 | Abonelik uyarılarını gönderir, süresi biten şirketi askıya alır |
| Her gece 01:30 | Bekleyen destek taleplerini çözer, kapatır, eskileri siler |
| Her gece 02:00 | Eski Asistan mesajlarını siler |
| Her gece 02:15 | Eski bildirimleri siler |
| Her gece 02:30 | Eski not alma onaylarını siler |
| Her gece 03:00 | Saklama süresi dolan mesajları ve dosyalarını siler |
| Saatte bir | Özeti çıkmamış toplantı konuşmalarını siler |
| Saatte bir | Yeni özetleri aranabilir hâle getirir |
| 10 dakikada bir | Süren toplantıları LiveKit ile eşitler |
| 5 dakikada bir | Mesaisi başlayan şirketlere sabah özetini gönderir |
| 1 Aralık 03:00 | Gelecek yılın sabit resmî tatillerini ekler |

İşlerin durumu `/hangfire` panelinde görülür. Panel, geliştirme bilgisayarı dışında uygulama sahibinin 30 dakikalık oturumunu ister.

## Sistemi izleme

| Kaynak | Ne söyler? |
|---|---|
| `GET /health/live` | Bu API ayakta mı? Gateway 5 saniyede bir sorar |
| Sistem durumu ekranı | Bütün servisler 5 dakikada bir denenir. Kesinti ve düzelme e-postayla bildirilir |
| Loglar | Konsol, günlük dosya (30 gün) ve Seq |
| Yavaş sorgu kaydı | Yarım saniyeyi geçen sorgular, değerleri yazılmadan |

Kullanıcı beklenmeyen bir hatada **hata kodu** görür. Aynı kod Seq'te aranınca o isteğin bütün satırları çıkar. Seq'i açmak için `deploy/seq` klasöründeki `.env.example` doldurulur:

```powershell
docker compose -f deploy/seq/docker-compose.yml up -d
```

Adres `http://localhost:5341`.

## Güncelleme

`docker compose up -d --build` iki API'yi birlikte yeniler, kısa bir kesinti olur. Sırayla yenilemek için:

```powershell
.\scripts\update-docker.ps1
```

Betik önce tabloları günceller, sonra API'leri tek tek yeniler (**rolling update**). Bir adım hata verirse durur ve sırası gelmeyen API eski sürümle çalışmaya devam eder.

Bir süre eski ve yeni kod aynı veritabanını kullanır. Bu yüzden sütun silme ya da yeniden adlandırma tek sürümde yapılmaz: önce yenisi eklenir, kod ona geçer, eskisi sonraki sürümde kaldırılır.

## Sorun giderme

| Belirti | Olası sebep |
|---|---|
| `required variable ... is missing a value` | `.env` dosyası yok ya da parola boş |
| `bind source path does not exist` | `secrets.json` bulunamadı. `.env` içindeki `USER_SECRETS_FILE` satırını kontrol edin |
| `migrate` hata verdi, API'ler açılmadı | `docker compose logs migrate`. En sık sebep eksik ya da hatalı bir ayardır |
| `password authentication failed` | `.env` içindeki `POSTGRES_PASSWORD` sonradan değişti. Parola sadece ilk açılışta okunur |
| `port is already allocated` | 7880 kapısında `atria-livekit`, 8080 kapısında başka bir uygulama açık |
| Toplantıya giriliyor ama görüntü yok | LiveKit kapıları kapalı ya da güvenlik duvarı 7882/udp'yi engelliyor |
| Değişiklik görünmüyor | `--build` yazılmadan açılmış, eski image çalışıyor |