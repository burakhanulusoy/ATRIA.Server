# Atria

[![tests](https://github.com/burakhanulusoy/atria.server/actions/workflows/tests.yml/badge.svg?branch=master)](https://github.com/burakhanulusoy/atria.server/actions/workflows/tests.yml)
[![docker](https://github.com/burakhanulusoy/atria.server/actions/workflows/docker.yml/badge.svg?branch=master)](https://github.com/burakhanulusoy/atria.server/actions/workflows/docker.yml)
![.NET 11](https://img.shields.io/badge/.NET-11-512BD4)
![PostgreSQL 17](https://img.shields.io/badge/PostgreSQL-17-4169E1)
![Redis 8](https://img.shields.io/badge/Redis-8-C6302B)

**Uzaktan ve hibrit çalışan şirketler için sanal ofis platformu. Bu depo, platformun sunucu tarafıdır.**

Çalışanlar birbirinin durumunu canlı görür, mesajlaşır, görüntülü toplantı yapar; izin, görev ve raporlar aynı yerden yürür. Birden çok şirket aynı sistemi kullanır, hiçbiri diğerinin verisini göremez.

> **In short:** Atria is a multi-tenant virtual office platform for remote and hybrid teams: live presence, encrypted messaging, video meetings, leave and task workflows, reports and an AI meeting assistant. This repository contains the backend, built with .NET 11, PostgreSQL, Redis, SignalR and LiveKit. It runs as two API replicas behind a YARP gateway and starts with a single Docker Compose command. Code comments and documentation are in Turkish.

| Belge | İçeriği |
|---|---|
| [Ürün tanıtımı (PDF)](docs/Atria-Tanitim.pdf) | Atria nedir, kimler için, neyi çözer. Teknik bilgi içermez |
| [Mimari](docs/mimari.md) | Katmanlar, bir isteğin yolu, canlı sinyaller, iki API |
| [Güvenlik](docs/guvenlik.md) | Giriş, oturum, yetki, şifreleme, kişisel veri |
| [Kararlar](docs/kararlar.md) | Neyi neden seçtik, neyi seçmedik, bedeli ne |
| [İşletim](docs/isletim.md) | Kurulum, ayarlar, arka plan işleri, izleme, güncelleme |

## Durum

| Parça | Durum |
|---|---|
| Sunucu tarafı | Tamamlandı, otomatik testlerle ve Docker'da deneniyor |
| Ekran tasarımları | Tamamlandı |
| Angular arayüzü | Sırada, ayrı bir depoda geliştirilecek |
| Canlı ortam | Henüz yok |

## Neler yapar?

| Alan | Özet |
|---|---|
| **Ofis** | Departmanlar kat olarak görünür. Müsait, meşgul, toplantıda, izinli gibi durumlar canlı değişir |
| **Mesajlaşma** | Özel sohbetler ve kanallar, dosya, tepki, sabitleme. Özel mesajlar şifreli saklanır |
| **Toplantı** | Görüntü, ekran paylaşımı, bekleme odası, toplantı içinde görev verme ve onaylama, PDF tutanak |
| **İzin** | İki aşamalı onay, bakiye ve devir hesabı, resmî tatiller, yıllık izin defteri |
| **Görevler** | Kişisel görevler ve yönetici onayıyla kapanan toplantı görevleri |
| **İnsan kaynakları** | Özlük bilgileri, zorunlu belgeler, hesap açma ve kapatma |
| **Raporlar** | Kişi, departman ve şirket raporları. PDF ve Excel |
| **Asistan** | Toplantı özeti, geçmiş toplantılara soru sorma, sabah özeti |
| **Yönetim** | Şirket kurma, abonelik, destek talepleri, sistem durumu, güvenlik izleme |

Beş rol vardır: uygulama sahibi, müdür, insan kaynakları, departman yöneticisi ve çalışan. Uygulama sahibi şirketleri kurar ama içeriklerini göremez.

## Mimari

```mermaid
flowchart LR
    T["Tarayıcı"] -->|"HTTP ve SignalR"| G["Gateway<br/>YARP"]
    T -->|"görüntü ve ses"| L["LiveKit<br/>SFU"]
    L -->|"webhook"| G
    G --> A
    subgraph A["İki eş API"]
        A1["API 1"]
        A2["API 2"]
    end
    A --> P[("PostgreSQL<br/>veri ve iş kuyruğu")]
    A --> R[("Redis<br/>ortak bellek")]
    A --> D["Dış servisler<br/>TurkeySMS, Turnstile, OpenAI,<br/>AWS S3, Azure Blob, SMTP"]
```

Kod **Onion Architecture** ile katmanlara ayrılmıştır: iş kuralları veritabanını ve dış servisleri tanımaz, sadece arayüzlerini bilir. Her işlem bir komut ya da sorgudur (**CQRS**, MediatR). Uygulama tek parça yayımlanır, içi 25 özellik modülüne bölünmüştür (**modular monolith**).

| Görev | Teknoloji |
|---|---|
| Uygulama | .NET 11, ASP.NET Core Minimal API, MediatR, FluentValidation |
| Veri | PostgreSQL 17, EF Core 11, Redis 8 |
| Gerçek zamanlı | SignalR, LiveKit (WebRTC) |
| Arka plan işleri | Hangfire |
| Yönlendirme | YARP: yük dağıtma, sağlık kontrolü, oturum yapışkanlığı |
| Belge üretimi | QuestPDF, ClosedXML |
| İzleme | Serilog, Seq, .NET Health Checks |
| Test ve teslim | xUnit v3, Testcontainers, Docker Compose, GitHub Actions |

## Dış servisler

| Servis | Ne için? | Denerken |
|---|---|---|
| **TurkeySMS** | Giriş, şifre yenileme ve numara doğrulama kodları | Sahtesi çalışır, SMS gitmez |
| **Cloudflare Turnstile** | Giriş, "Şifremi unuttum" ve destek formunda bot kontrolü | Kapalı |
| **LiveKit** | Görüntülü toplantı ve birebir arama | Docker'da kendi sunucumuz. Tek ayarla **LiveKit Cloud**'a geçilir |
| **AWS S3** | Özlük belgeleri ve sohbet dosyaları | Kendi hesabınız gerekir |
| **Azure Blob Storage** | Profil fotoğrafları ve şirket logoları | Kendi hesabınız gerekir |
| **OpenAI** | Konuşmayı yazıya çevirme, toplantı özeti, Asistan | Sahtesi çalışır, ücret oluşmaz |
| **SMTP** (Gmail) | Hesap, güvenlik, izin, destek ve sistem e-postaları | Kapalı |

Her biri bir arayüzün arkasındadır, iş kuralları hangi firmanın kullanıldığını bilmez: [Mimari](docs/mimari.md#dış-servisler). Uygulamayı telefonda ya da başka bir bilgisayarda denemek için **ngrok** kullanılır: [İşletim](docs/isletim.md#dışarıya-açma-ngrok).

## Öne çıkan çözümler

**Aynı anda gelen istekler bakiyeyi aşamaz.** Aynı kişinin iki izin talebi iki ayrı API'ye aynı anda düşse bile PostgreSQL advisory lock ile sıraya girer. Hata önce testle gösterildi, sonra düzeltildi: [işleyici](Core/ATRIA.Application/Features/Leaves/Handlers/CreateLeaveRequestHandler.cs), [test](Tests/ATRIA.IntegrationTests/Leaves/LeaveBalanceTests.cs).

**Şirket ayrılığı geliştiricinin dikkatine bırakılmaz.** Şirket kimliği token'dan gelir, EF Core her sorguya şirket koşulunu kendisi ekler: [AppDbContext](Infrastructure/ATRIA.Persistence/Context/AppDbContext.cs), [test](Tests/ATRIA.IntegrationTests/Security/CompanyIsolationTests.cs).

**Bir API düşünce sistem çalışmaya devam eder.** Gateway düşen kopyayı en geç birkaç saniyede fark eder. Çevrimiçi listesi, istek sınırları ve oturum bilgisi Redis'te ortaktır; Redis kapanırsa her API kendi belleğiyle sürer: [RedisPresenceStore](Infrastructure/ATRIA.Infrastructure/Services/Presence/RedisPresenceStore.cs), [test](Tests/ATRIA.IntegrationTests/TwoApis/TwoApisTests.cs).

**JWT süresi dolmadan geçersiz kılınabilir.** Token güvenlik damgasının özetini taşır. Şifre değişince ya da hesap kapanınca eski oturum iki API'de de düşer: [SessionStampValidator](Infrastructure/ATRIA.Infrastructure/Services/Auth/SessionStampValidator.cs).

**Asistan cevabını kaynağa dayandırır.** Model her maddenin hangi toplantıya dayandığını yazmak zorundadır, dayanağı olmayan madde atılır. Kişinin göremeyeceği toplantı modele hiç gönderilmez: [MeetingGrounding](Core/ATRIA.Application/Features/MeetingMemories/Helpers/MeetingGrounding.cs).

**Performans ölçülerek düzeltildi.** 100 şirket, 5.000 kişi ve 3 milyon mesajlık veriyle 38 ekran ölçüldü:

| Ekran | Önce | Sonra |
|---|---|---|
| Sohbet listesi (müdür) | 2,26 sn | 27 ms |
| Sohbet listesi (çalışan) | 1,28 sn | 18 ms |
| 500 kişinin bir yıllık raporu | hata | 2,6 sn |

## Çalıştırma

Gereken tek şey Docker'dır. Bilgisayara .NET ya da PostgreSQL kurmak gerekmez.

**1. Ayar dosyalarını oluşturun.** İkisi de `.gitignore` içindedir, depoya gitmez.

```bash
cp .env.example .env
cp secrets.example.json secrets.json
```

**2. Doldurun.**

- `.env` içinde üç parolayı değiştirin ve `USER_SECRETS_FILE=./secrets.json` satırının başındaki `#` işaretini kaldırın.
- `secrets.json` içinde `YAZ` ile başlayan değerleri değiştirin. Docker'da `ConnectionStrings`, `Redis` ve `LiveKit` bölümleri kullanılmaz, olduğu gibi bırakılabilir.

32 baytlık rastgele anahtar üretmek için:

```bash
openssl rand -base64 32
```

```powershell
$b = New-Object byte[] 32; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b); [Convert]::ToBase64String($b)
```

**3. Başlatın.**

```bash
docker compose up -d --build
```

Tablolar ve örnek şirket kendiliğinden kurulur. Adres `http://localhost:8080`, API belgesi `http://localhost:8080/scalar`.

**4. Giriş yapın.** `POST http://localhost:8080/api/auth/login`

```json
{
  "companyCode": "ABC-4821",
  "loginName": "selim.erturk",
  "password": "secrets.json içindeki DevSeed:Password",
  "rememberMe": false
}
```

SMS, yapay zekâ ve e-posta bu kurulumda sahtedir ya da kapalıdır: hiçbir şey gönderilmez, ücret oluşmaz. Dosya yüklemek için kendi S3 ve Azure Blob bilgileriniz gerekir. Visual Studio ile çalıştırma ve bütün ayarların listesi [İşletim](docs/isletim.md) belgesindedir.

## Testler

| Proje | Neyi dener? | Gereken |
|---|---|---|
| [`ATRIA.UnitTests`](Tests/ATRIA.UnitTests) | Hesaplar ve kurallar: izin, rapor, abonelik, bütçe | .NET 11 SDK |
| [`ATRIA.IntegrationTests`](Tests/ATRIA.IntegrationTests) | API'nin tamamı: giriş, roller, şirket ayrılığı, gizlilik, iki API birlikte | .NET 11 SDK, Docker |

```bash
dotnet test ATRIA.Server.slnx
```

Entegrasyon testleri gerçek PostgreSQL ve Redis ile çalışır, sadece dış servisler sahtedir. Her pull request'te GitHub Actions iki iş yürütür: `tests` kodu derleyip testleri çalıştırır, `docker` bütün sistemi açıp giriş yapar, PDF indirir ve bir API'yi kapatarak dener.

## Proje yapısı

```text
Core/
  ATRIA.Domain            Varlıklar ve sabitler. Hiçbir katmanı tanımaz
  ATRIA.Application       İş kuralları, özellik modülleri, arayüzler
Infrastructure/
  ATRIA.Persistence       EF Core, sorgular, migration'lar
  ATRIA.Infrastructure    Redis, LiveKit, S3, e-posta, SMS, yapay zekâ, Hangfire
Presentation/
  ATRIA.API               Uç noktalar, SignalR hub'ları, güvenlik ara katmanları
  ATRIA.Gateway           Yönlendirici
Tests/                    Kural ve entegrasyon testleri
deploy/                   Redis, LiveKit ve Seq için tek tek kurulumlar
docs/                     Belgeler
scripts/                  Geliştirme ve güncelleme betikleri
```

## Güvenlik

Bir güvenlik açığı bulduysanız lütfen herkese açık issue açmayın, [SECURITY.md](SECURITY.md) içindeki yolu izleyin.

## Lisans

Tüm hakları saklıdır. Kod incelenebilir ve yalnızca değerlendirme amacıyla kişinin kendi bilgisayarında çalıştırılabilir. Dağıtılamaz, yayına alınamaz ve ticari olarak kullanılamaz. Ayrıntı: [LICENSE.txt](LICENSE.txt).