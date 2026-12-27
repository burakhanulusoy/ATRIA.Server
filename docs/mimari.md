# Mimari

Bu belge Atria'nın sunucu tarafının nasıl çalıştığını anlatır. Seçimlerin gerekçeleri [Kararlar](kararlar.md), koruma önlemleri [Güvenlik](guvenlik.md) belgesindedir.

- [Katmanlar](#katmanlar)
- [Bir isteğin yolu](#bir-isteğin-yolu)
- [Şirketlerin ayrılığı](#şirketlerin-ayrılığı)
- [Canlı sinyaller](#canlı-sinyaller)
- [Redis'in görevi](#redisin-görevi)
- [Görüntülü toplantı](#görüntülü-toplantı)
- [Arka plan işleri](#arka-plan-işleri)
- [Yapay zekâ](#yapay-zekâ)
- [Dosyalar](#dosyalar)
- [Dış servisler](#dış-servisler)



## Katmanlar

Bağımlılık her zaman içeri bakar. İş kuralları veritabanını, S3'ü ya da OpenAI'ı tanımaz; sadece arayüzlerini bilir.

```mermaid
flowchart LR
    API["API<br/>uç noktalar, hub'lar"] --> PER["Persistence<br/>EF Core, sorgular"]
    API --> INF["Infrastructure<br/>dış servisler"]
    PER --> APP["Application<br/>iş kuralları"]
    INF --> APP
    APP --> DOM["Domain<br/>kavramlar"]
```

| Katman | Cevapladığı soru | Yeri |
|---|---|---|
| Domain | Bu işte hangi kavramlar var? | [`Core/ATRIA.Domain`](../Core/ATRIA.Domain) |
| Application | Kim, neyi, hangi kuralla yapabilir? | [`Core/ATRIA.Application`](../Core/ATRIA.Application) |
| Persistence | Veri nasıl saklanır ve okunur? | [`Infrastructure/ATRIA.Persistence`](../Infrastructure/ATRIA.Persistence) |
| Infrastructure | Dış servislerle nasıl konuşulur? | [`Infrastructure/ATRIA.Infrastructure`](../Infrastructure/ATRIA.Infrastructure) |
| API | İstek nereden girer, cevap nasıl çıkar? | [`Presentation/ATRIA.API`](../Presentation/ATRIA.API) |
| Gateway | İstek hangi API'ye gider? | [`Presentation/ATRIA.Gateway`](../Presentation/ATRIA.Gateway) |

Bir özelliğin bütün parçaları aynı klasörde durur (**vertical slice**). Örneğin izin modülü:

```text
Features/Leaves/
  Commands      Ne isteniyor? (talep oluştur, karar ver, kısalt)
  Queries       Ne okunuyor? (listem, takvim, bakiye)
  Validators    İstek biçim olarak doğru mu?
  Handlers      Kuralı uygulayan sınıflar
  Services      Birden çok işleyicinin kullandığı hesaplar
  Helpers       Küçük ve bağımsız yardımcılar
  Results       Dışarıya dönen cevaplar
  Jobs          Zamanlanmış işler
```

## Bir isteğin yolu

Her istek aynı duraklardan sırayla geçer. Yeni bir özellik yazılırken güvenlik ve hata yönetimi hazır gelir.

| Sıra | Durak | Görevi | Durdurursa |
|---|---|---|---|
| 1 | Gateway | Gerçek IP'yi belirler, sağlıklı bir API seçer | 502 |
| 2 | Kimlik | Token'ı ve oturum damgasını doğrular | 401 |
| 3 | İstek sınırı | Kişi ya da IP başına sayar | 429 |
| 4 | Yetki | Uç noktanın rol kuralına bakar | 403 |
| 5 | `LoggingBehavior` | Başarısız ve yavaş isteği yazar, içeriği yazmaz | |
| 6 | `ValidationBehavior` | İstek biçim olarak doğru mu? | 400 |
| 7 | Handler | İş kuralını uygular | 400, 403, 404, 409 |
| 8 | `UnitOfWork` | Değişiklikleri tek seferde kaydeder | 409, kayıt bu arada değiştiyse |

404, kaydın olmadığını ya da varlığının bu kişiye söylenmediğini anlatır. 409, isteğin doğru olduğunu ama kaydın şu anki durumuyla çakıştığını anlatır.

Uç nokta sadece isteği MediatR'a verir, iş kuralı içermez. Veri değiştiren istekler **command**, okuyanlar **query** olarak ayrılır. Yazma tarafı entity ve repository ile, okuma tarafı ekrana özel sorgularla (`ReadService`) çalışır. Veritabanı tektir.

Beklenen hatalar exception ile değil `BaseResult` ile döner. Beklenmeyen hatayı [`GlobalExceptionHandler`](../Presentation/ATRIA.API/ExceptionHandlers/GlobalExceptionHandler.cs) yakalar: kullanıcı genel bir mesaj ve hata kodu görür, ayrıntı sadece logda durur.

## Şirketlerin ayrılığı

Bütün şirketler aynı tabloları kullanır (**shared schema multi-tenancy**). Şirket kimliği istekten değil token'dan okunur. [`AppDbContext`](../Infrastructure/ATRIA.Persistence/Context/AppDbContext.cs) içindeki global query filter her sorguya şirket koşulunu ekler.

Filtreyi kapatması gereken yerler (zamanlanmış işler, uygulama sahibinin ekranları) bunu açıkça yazar ve koşulu elle ekler. Başka şirketin kaydını isteyen kişi 404 alır; bu davranış [`CompanyIsolationTests`](../Tests/ATRIA.IntegrationTests/Security/CompanyIsolationTests.cs) ile denenir.

## Canlı sinyaller

Asıl kayıt her zaman veritabanındadır. SignalR sinyali "ekranını güncelle" haberidir; kaybolması veri kaybı değildir.

```mermaid
sequenceDiagram
    participant A as Ahmet
    participant API1 as API 1
    participant PG as PostgreSQL
    participant R as Redis
    participant API2 as API 2
    participant E as Elif
    A->>API1: mesaj gönder
    API1->>PG: kaydet
    API1->>R: yayınla
    R->>API2: ilet
    API2->>E: canlı sinyal
    API1-->>A: 200
```

İki kişi farklı API'lere bağlı olabilir, bu yüzden sinyal Redis üzerinden bütün API'lere dağılır (**backplane**). Gateway bir bağlantının bütün isteklerini çerezle aynı API'ye gönderir (**sticky session**).

## Redis'in görevi

| Bilgi | Neden ortak olmalı? |
|---|---|
| Kim çevrimiçi? | Her API sadece kendi bağlantılarını bilir. Kayıtlar 30 saniyede bir tazelenir, 90 saniye tazelenmeyen düşer |
| İstek sayaçları | API'ler ayrı sayarsa sınır fiilen API sayısı kadar katlanır |
| Oturum damgası | Bir API'de değişen şifre diğerinde de geçerli olmalıdır |
| Nöbet (distributed lock) | "Uzakta" ve sistem kontrolünü aynı anda tek API yapmalıdır |

Redis'e isim ve mesaj yazılmaz, diske yedek alınmaz. Redis'e ulaşılamazsa her API kendi belleğiyle devam eder; sayaçlar ayrı sayılır, canlı sinyaller aksar, hiçbir istek bu yüzden hata almaz.

## Görüntülü toplantı

Görüntü ve ses API'den geçmez. Tarayıcı doğrudan LiveKit'e bağlanır; LiveKit bir **SFU**'dur, herkesin görüntüsünü bir kez alıp diğerlerine dağıtır.

```mermaid
sequenceDiagram
    participant T as Tarayıcı
    participant API as API
    participant L as LiveKit
    T->>API: toplantıya katıl
    API->>API: yetki, davet, kapasite
    API-->>T: odaya özel, süreli bilet
    T->>L: biletle bağlan
    L->>API: imzalı webhook: katıldı
    API->>API: katılımı kaydet, durumu "Toplantıda" yap
```

- Odaları sadece API açar. Eski bileti olan biri, biten toplantının odasını yeniden açamaz.
- Webhook'un imzası doğrulanır. Kaybolan webhook ihtimaline karşı 10 dakikada bir çalışan iş, veritabanını LiveKit'teki gerçek durumla eşitler (**reconciliation**).
- Yönetici düşerse 60 saniye beklenir, ardından yöneticilik sıradaki kişiye geçer. Herkes düşerse toplantı 5 dakika sonra kapanır.

## Arka plan işleri

Kullanıcının beklemesi gerekmeyen işler Hangfire kuyruğuna yazılır. Kuyruk PostgreSQL'dedir: API yeniden başlasa da iş kaybolmaz, hata olursa artan aralıklarla yeniden denenir. İki API aynı kuyruğu kullanır, bir işi tek API alır. Zamanlanmış işlerin listesi [İşletim](isletim.md#zamanlanmış-işler) belgesindedir.

## Yapay zekâ

```mermaid
flowchart LR
    A["Onay veren<br/>kişinin sesi"] --> B["Yazıya çevirme<br/>ses saklanmaz"]
    B --> C["Şifreli metin<br/>en çok 24 saat"]
    C --> D["Toplantı özeti<br/>şifreli"]
    D --> E["Aranabilir özet"]
    E --> F["Asistan cevabı<br/>kaynak toplantıyla"]
```

- Bütün istekler tek bir sınıftan geçer: [`AiClient`](../Core/ATRIA.Application/Features/Ai/Services/AiClient.cs). Doğru modeli seçer, bütçeyi kontrol eder, masrafı yazar, ana model cevap vermezse yedeğe geçer.
- Asistan önce kişinin görebildiği ilgili özetleri bulur, model sadece onlardan cevap verir (**RAG**). Dayanağı gösterilmeyen madde atılır (**grounding**).
- Karar listesi gibi kesin olması gereken cevapları model değil kod hazırlar.
- Sağlayıcı bir arayüzün arkasındadır. Geliştirme ortamında ve testlerde sahtesi çalışır.

## Dosyalar

Sohbet dosyaları (en fazla 100 MB) API'den geçmez:

```mermaid
sequenceDiagram
    participant T as Tarayıcı
    participant API as API
    participant S as S3
    T->>API: yükleme adresi iste
    API-->>T: 10 dakika geçerli imzalı adres
    T->>S: dosyayı doğrudan yükle
    T->>API: mesajı gönder
    API->>S: boyutu ve ilk baytları kontrol et
    API->>S: kalıcı klasöre taşı
    API-->>T: mesaj kaydedildi
```

Özlük belgeleri küçük ve hassas olduğu için API üzerinden yüklenir. Profil fotoğrafları ve logolar Azure Blob'da durur.


## Dış servisler

Application katmanı sadece arayüzü bilir, gerçek sınıf Infrastructure'dadır (**dependency inversion**). Servis değişince yeni bir sınıf yazılır, iş kuralları ve testler aynı kalır.

| İş | Arayüz | Gerçek sınıf | Geliştirmede |
|---|---|---|---|
| SMS kodu | [`IVerificationCodeSender`](../Core/ATRIA.Application/Contracts/Infrastructure/IVerificationCodeSender.cs) | [`TurkeySmsCodeSender`](../Infrastructure/ATRIA.Infrastructure/Services/Sms/TurkeySmsCodeSender.cs) | `LogCodeSender`: kod log'a yazılır |
| Bot kontrolü | [`ITurnstileVerifier`](../Core/ATRIA.Application/Contracts/Infrastructure/ITurnstileVerifier.cs) | [`CloudflareTurnstileVerifier`](../Infrastructure/ATRIA.Infrastructure/Services/Turnstile/CloudflareTurnstileVerifier.cs) | `DisabledTurnstileVerifier` |
| Toplantı ve arama | [`ILiveKitService`](../Core/ATRIA.Application/Contracts/Infrastructure/ILiveKitService.cs) | [`LiveKitService`](../Infrastructure/ATRIA.Infrastructure/Services/LiveKit/LiveKitService.cs) | Aynı sınıf, Docker'daki LiveKit |
| Özlük belgesi | [`IDocumentStorage`](../Core/ATRIA.Application/Contracts/Infrastructure/IDocumentStorage.cs) | [`S3DocumentStorage`](../Infrastructure/ATRIA.Infrastructure/Services/Storage/S3DocumentStorage.cs) | Aynı sınıf |
| Sohbet dosyası | [`IChatAttachmentStorage`](../Core/ATRIA.Application/Contracts/Infrastructure/IChatAttachmentStorage.cs) | [`S3ChatAttachmentStorage`](../Infrastructure/ATRIA.Infrastructure/Services/Storage/S3ChatAttachmentStorage.cs) | Aynı sınıf |
| Fotoğraf ve logo | [`IImageStorage`](../Core/ATRIA.Application/Contracts/Infrastructure/IImageStorage.cs) | [`AzureImageStorage`](../Infrastructure/ATRIA.Infrastructure/Services/Storage/AzureImageStorage.cs) | Aynı sınıf |
| Yapay zekâ | [`IAiProvider`](../Core/ATRIA.Application/Contracts/Infrastructure/IAiProvider.cs) | [`OpenAiProvider`](../Infrastructure/ATRIA.Infrastructure/Services/Ai/OpenAiProvider.cs) | `FakeAiProvider`: hazır cevap verir |
| E-posta | [`IEmailService`](../Core/ATRIA.Application/Contracts/Infrastructure/IEmailService.cs) | [`SmtpEmailService`](../Infrastructure/ATRIA.Infrastructure/Services/Email/SmtpEmailService.cs) | Aynı sınıf, gönderim kapatılabilir |

Hangi sınıfın çalışacağını ayarlar seçer. Sahte SMS ve yapay zekâ geliştirme dışında seçilirse uygulama açılmaz. Turnstile dışındaki servislerin ayakta olup olmadığı 5 dakikada bir denenir: [İşletim](isletim.md#sistemi-izleme).
