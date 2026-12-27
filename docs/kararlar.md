# Kararlar

Önemli mimari kararlar, gerekçeleri ve bedelleri (**Architecture Decision Records**). Her kararın bir bedeli vardır; bu belge bedeli gizlemek için değil göstermek için yazıldı.

| # | Karar | Seçilmeyen |
|---|---|---|
| [1](#1-modüler-monolit) | Modüler monolit | Mikroservis |
| [2](#2-onion-architecture) | Onion Architecture | Tek proje, düz katman |
| [3](#3-kod-düzeyinde-cqrs) | Kod düzeyinde CQRS, tek veritabanı | Ayrı okuma veritabanı |
| [4](#4-ortak-tablolarla-çok-kiracılılık) | Ortak tablolar ve otomatik filtre | Şirket başına veritabanı |
| [5](#5-beklenen-hatalar-için-result-pattern) | Beklenen hatalar için `BaseResult` | Exception |
| [6](#6-eşzamanlılık-için-duruma-göre-araç) | Duruma göre kilit ya da sürüm kontrolü | Her yerde Serializable |
| [7](#7-damgalı-jwt) | Güvenlik damgalı JWT | Saf JWT, sunucu oturumu |
| [8](#8-redis-ortak-bellek-önbellek-değil) | Redis ortak bellek olarak | Sorgu önbelleği |
| [9](#9-hangfire) | Hangfire | RabbitMQ |
| [10](#10-livekit) | LiveKit (SFU) | Tarayıcıdan tarayıcıya bağlantı |
| [11](#11-gerçek-veritabanıyla-test) | Gerçek PostgreSQL ve Redis ile test | Bellek içi veritabanı |
| [12](#12-tabloları-kuran-ayrı-container) | Migration için ayrı container | API açılışında migration |
| [13](#13-toplantı-araması-postgresqlde) | Anlam vektörleri PostgreSQL'de, arama kodda | Vektör veritabanı |

## 1. Modüler monolit

**Neden:** Tek geliştirici var ve canlı trafik yok. Mikroservis; ağ hataları, dağıtık işlem ve ayrı ayrı yayımlama yükü getirirdi. Uygulama tek parça yayımlanır, modüllerin sınırları bellidir.

**Bedeli:** Tek bir modül ayrı ölçeklenemez, bütün uygulama çoğaltılır. İhtiyaç doğarsa ilk ayrılacak aday yapay zekâ modülüdür.

## 2. Onion Architecture

**Neden:** Yedi dış servis var: S3, Azure Blob, SMTP, SMS, OpenAI, LiveKit ve Turnstile. İş kuralları bunların hiçbirini tanımaz; testlerde sahteleri takılır, sağlayıcı değişince kural kodu değişmez.

**Bedeli:** Daha çok dosya ve arayüz. Küçük bir projede gereksiz olurdu.

## 3. Kod düzeyinde CQRS

**Neden:** Yazma tarafında kurallar, okuma tarafında hız önemlidir. Ayrı sınıflar ikisini birbirine karıştırmaz. Ayrı bir okuma veritabanı ise eşitleme gecikmesi getirirdi.

**Bedeli:** Akış dolaylıdır: uç noktadan işleyiciye MediatR üzerinden gidilir.

## 4. Ortak tablolarla çok kiracılılık

**Neden:** Hedef, küçük ve orta ölçekli şirketler. Şirket başına veritabanı; migration, bağlantı havuzu ve yedek yükünü şirket sayısı kadar katlardı. Şirket koşulunu EF Core her sorguya kendisi ekler, geliştiricinin hatırlaması gerekmez.

**Bedeli:** Ayrım uygulama düzeyindedir. Filtre bilerek kapatılan yerlerde koşul elle yazılır ve bu yerler dikkat ister. Bir sonraki sertleştirme adımı PostgreSQL row-level security olur.

## 5. Beklenen hatalar için Result pattern

**Neden:** Bakiyenin yetmemesi bir istisna değil, sık görülen bir sonuçtur. `BaseResult` ile döner, arayüz hep aynı biçimi okur. Exception gerçekten beklenmeyen hatalara kalır.

**Bedeli:** İşleyici her adımda sonucu kontrol etmek zorundadır.

## 6. Eşzamanlılık için duruma göre araç

| Durum | Araç | Örnek |
|---|---|---|
| Var olan kayıt değişiyor | Sürüm kontrolü (`xmin`) | İki İK aynı izni onaylar, ikincisi 409 alır |
| Önce bakılıp yeni kayıt yazılıyor | PostgreSQL advisory lock | Aynı anda gelen iki izin talebi bakiyeyi aşamaz |
| Aynı kayıt iki kez gelmemeli | Benzersiz indeks | Aynı ses parçası iki kez yazılmaz |
| Birkaç kayıt birlikte yazılmalı | Transaction | Şirket, müdür ve departmanlar birlikte kurulur |

**Neden:** `xmin` var olan satırı korur; iki istek de yeni satır ekliyorsa çakışacak ortak satır yoktur. C# `lock` ise tek uygulamanın içinde çalışır, iki API birbirini görmez. Her yerde Serializable kullanmak yeniden deneme kodu gerektirirdi.

**Bedeli:** Kilit anahtarının doğru seçilmesi geliştiricinin sorumluluğundadır. Unutulan yer testle yakalanmalıdır.

## 7. Damgalı JWT

**Neden:** Saf JWT süresi dolmadan geçersiz kılınamaz. Token'a güvenlik damgasının özeti eklenir, her istekte güncel damgayla karşılaştırılır. Şifre değişince eski oturumlar düşer.

**Bedeli:** Sistem tamamen durumsuz değildir. Redis'e ulaşılamazsa eski oturum diğer API'de en fazla bir dakika daha geçerli kalabilir.

## 8. Redis: ortak bellek, önbellek değil

**Neden:** İki API'nin aynı çevrimiçi listesini ve sayaçları görmesi gerekir. Yavaş sorgular ise önbelleğe alınmadı, düzeltildi: sohbet listesi 2,26 saniyeden 27 milisaniyeye indi. Önbellek, bayat veri ve temizleme sorunu getirirdi.

**Bedeli:** İşletilecek bir parça daha. Kapanırsa canlı sinyaller aksar, uygulama çalışmaya devam eder.

## 9. Hangfire

**Neden:** İhtiyaç gecikmeli iş, gece işi ve yeniden denemeydi. Hangfire bunları var olan PostgreSQL ile verir, yeni bir sunucu istemez. Servisler arasında olay akışı olsaydı mesaj kuyruğu seçilirdi.

**Bedeli:** İş en az bir kez çalışır, bazen iki kez çalışabilir. İşler tekrar çalışınca zarar vermeyecek şekilde yazılmalıdır (**idempotency**).

## 10. LiveKit

**Neden:** Tarayıcıdan tarayıcıya bağlantıda on kişilik toplantıda herkes görüntüsünü dokuz kez yükler. SFU'da bir kez yükler. LiveKit açık kaynaktır ve kendi sunucumuzda çalıştırılabilir.

**Bedeli:** Medya trafiği sunucudan geçer; canlıda bant genişliği ve TURN ayarı planlanmalıdır.

## 11. Gerçek veritabanıyla test

**Neden:** Bellek içi veritabanı kilitleri, indeksleri ve PostgreSQL'e özgü davranışı denemez. İzin bakiyesindeki eşzamanlılık hatası orada hiç görünmezdi. Testcontainers gerçek PostgreSQL ve Redis'i test süresince açar.

**Bedeli:** Testler Docker ister ve daha yavaş açılır.

## 12. Tabloları kuran ayrı container

**Neden:** İki API aynı anda migration çalıştırmaya kalkarsa çakışır. Tabloları tek seferlik bir container kurar ve kapanır; hata verirse API'ler açılmaz. Güncelleme betiğiyle yenilenirken hata çıkarsa eski sürüm çalışmaya devam eder.

**Bedeli:** Yayımlama bir adım uzar. Bir süre eski ve yeni kod aynı tabloları kullandığı için sütun silme gibi değişiklikler iki sürüme bölünmelidir (**expand and contract**).

## 13. Toplantı araması PostgreSQL'de

**Neden:** Bir şirketin toplantı sayısı bugün küçüktür. Vektörler şifreli saklanır ve kodda karşılaştırılır; yetki ve şirket filtresi diğer bütün sorgularla aynı yerden geçer.

**Bedeli:** Şirket başına binlerce toplantıda yavaşlar. O noktada `pgvector` eklenecektir.