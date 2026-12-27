# Güvenlik politikası

Atria kişisel veri işlemek üzere tasarlandı, bu nedenle güvenlik bildirimleri önceliklidir.

## Açık nasıl bildirilir?

Lütfen herkese açık issue ya da pull request **açmayın**. Bunun yerine GitHub'ın özel bildirim formunu kullanın:

1. Deponun **Security** sekmesine girin.
2. **Report a vulnerability** düğmesine basın.

Bildirimi sadece depo sahibi görür. Şunları yazmanız incelemeyi hızlandırır:

- Açığın ne olduğu ve hangi dosyada ya da adreste bulunduğu
- Adım adım nasıl tekrarlanacağı
- Neye yol açabileceği (örneğin başka bir şirketin verisini görmek)

Bildirim incelenir ve aynı form üzerinden cevaplanır. Düzeltme yayımlanana kadar ayrıntıları paylaşmamanız rica olunur.

## Kapsam

| Kapsam içinde | Kapsam dışında |
|---|---|
| `master` dalının güncel hâli | Eski commit'ler |
| Şirketler arası veri sızması, yetki aşımı, oturum ve token hataları | `/api/dev` uçları ve `wwwroot/dev` sayfaları (sadece geliştirme ortamında açılır) |
| Şifreleme, dosya yükleme ve giriş adımlarındaki hatalar | Örnek dosyalardaki sahte değerler |
| Depoya yanlışlıkla girmiş gerçek anahtar ya da kişisel veri | Üçüncü taraf servislerin kendi açıkları |

Denemelerinizi sadece kendi bilgisayarınızdaki kurulumda yapın. Alınan önlemler [güvenlik belgesinde](docs/guvenlik.md) anlatılır.

---

**In English:** please do not open a public issue for a vulnerability. Use **Security > Report a vulnerability** on this repository; only the owner can see your report.