using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using System.Net;

namespace ATRIA.Application.Contracts.Persistence;

// Doğrulama kodları tablosu. Ekleme ve değişiklikler IUnitOfWork.SaveChangesAsync ile kaydedilir;
// toplu geçersiz kılma ve temizlik doğrudan SQL'dir (ExecuteUpdate / ExecuteDelete).
// Kararlar: proje notları, "Profilim P3 kararları (18 Aralık 2026)".
public interface IVerificationCodeStore
{
    void Add(VerificationCode code);

    // Kişinin bu amaçtaki kullanılmamış ve geçersiz kılınmamış son kodu (süresi dolmuş olabilir). Takip edilen nesne döner.
    Task<VerificationCode?> GetActiveAsync(Guid userId, VerificationPurpose purpose, CancellationToken cancellationToken = default);

    // Kişiye bu amaçla en son ne zaman kod gönderildi (60 saniye kuralı)
    Task<DateTime?> GetLastSentAtAsync(Guid userId, VerificationPurpose purpose, CancellationToken cancellationToken = default);

    // Kişiye bu kanaldan sinceUtc'den beri gönderilen kod sayısı (bütün amaçlar; saatlik ve günlük sınır)
    Task<int> CountSentSinceAsync(Guid userId, VerificationChannel channel, DateTime sinceUtc, CancellationToken cancellationToken = default);

    // Bu IP'den sinceUtc'den beri kaç FARKLI hesaba kod istendi (giriş kodları sayılmaz)
    Task<int> CountUsersFromIpSinceAsync(IPAddress ipAddress, DateTime sinceUtc, CancellationToken cancellationToken = default);

    // Kişinin bu amaçtaki açık kodlarını geçersiz kılar (yeni kod eskisini geçersiz kılar)
    Task InvalidateActiveAsync(Guid userId, VerificationPurpose purpose, DateTime nowUtc, CancellationToken cancellationToken = default);

    // Gece temizliği: beforeUtc'den önce oluşturulan kodları GERÇEKTEN siler
    Task<int> DeleteOlderThanAsync(DateTime beforeUtc, CancellationToken cancellationToken = default);
}