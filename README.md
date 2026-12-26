# ATRIA.Server

[![tests](https://github.com/burakhanulusoy/atria.server/actions/workflows/tests.yml/badge.svg?branch=master)](https://github.com/burakhanulusoy/atria.server/actions/workflows/tests.yml)

Atria sanal ofisinin arka ucu: .NET 11, PostgreSQL, Redis, SignalR, LiveKit.

## Testler

| Proje | Ne dener? | Ne ister? |
|---|---|---|
| `Tests/ATRIA.UnitTests` | Kurallar: izin, rapor, abonelik, gizli numaralar | Hiçbir şey |
| `Tests/ATRIA.IntegrationTests` | API'nin tamamı: giriş, oturum, roller, şirketlerin ayrılığı, iki API | Docker |

```powershell
dotnet test ATRIA.Server.slnx
```

Testler her gönderimde GitHub Actions'ta da çalışır. PostgreSQL ve Redis geçici açılır, anahtarlar her seferinde yeniden üretilir.