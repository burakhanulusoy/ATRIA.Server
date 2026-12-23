using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Auth.Results;
using ATRIA.Application.Features.Verification.Services;
using ATRIA.Domain.Entities;
using System.Security.Cryptography;

namespace ATRIA.Application.Features.Auth.Services;

// Yedek kodların kuralları tek yerde: üretme, "Kaydettim" ile geçerli yapma, girişte kullanma, durum.
// Yeni takım "Kaydettim" denene kadar geçersizdir ve ESKİ takım çalışmaya devam eder: sayfa kapanırsa kimse kodsuz kalmaz.
// Kararlar: proje notları, "İki adımlı giriş kararları (23 Aralık 2026)".
public class BackupCodeService(
    IBackupCodeStore codeStore,
    VerificationCodeHasher hasher)
{
    public const int CodeCount = 10;
    private const int LowThreshold = 3;
    private const int CodeLength = 8;

    // Karışan harf ve rakamlar yok: 0/O, 1/I/L
    private const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    // Yedek kod sadece uygulama sahibinde (şirketi olmayan tek hesap); diğerlerinin numarasını İK düzeltebilir
    public static bool IsAvailableFor(AppUser user)
    {
        return user.CompanyId is null;
    }

    // 10 yeni kod üretir; "Kaydettim" denmemiş eskiler iptal olur. KAYDETMEZ (çağıranın kaydıyla yazılır).
    public async Task<NewBackupCodes> CreateAsync(AppUser user, DateTime nowUtc, CancellationToken cancellationToken)
    {
        foreach (BackupCode pending in await codeStore.GetPendingAsync(user.Id, cancellationToken))
        {
            pending.RevokedAt = nowUtc;
        }

        Guid batchId = Guid.CreateVersion7();
        List<string> codes = GenerateDistinctCodes();

        codeStore.AddRange(codes.Select(code => new BackupCode
        {
            UserId = user.Id,
            BatchId = batchId,
            CodeHash = hasher.HashBackupCode(user.Id, code)
        }));

        return new NewBackupCodes(batchId, codes.Select(Format).ToList());
    }

    // "Kaydettim": ekrandaki takım geçerli olur, eskisi iptal. Takım bulunamazsa null; yoksa eski takım var mıydı (yenileme mi).
    // KAYDETMEZ (çağıranın kaydıyla yazılır).
    public async Task<bool?> ConfirmAsync(Guid userId, Guid batchId, DateTime nowUtc, CancellationToken cancellationToken)
    {
        List<BackupCode> batch = (await codeStore.GetPendingAsync(userId, cancellationToken))
            .Where(c => c.BatchId == batchId)
            .ToList();
        if (batch.Count == 0)
        {
            return null;
        }

        IReadOnlyList<BackupCode> previous = await codeStore.GetConfirmedAsync(userId, cancellationToken);
        foreach (BackupCode code in previous)
        {
            code.RevokedAt = nowUtc;
        }

        foreach (BackupCode code in batch)
        {
            code.ConfirmedAt = nowUtc;
        }

        return previous.Count > 0;
    }

    // Girişte kullanır: doğruysa kod HEMEN harcanır ve kalan sayı döner; yanlış ya da kullanılmışsa null
    public async Task<int?> UseAsync(AppUser user, string input, DateTime nowUtc, CancellationToken cancellationToken)
    {
        string hash = hasher.HashBackupCode(user.Id, Normalize(input));
        List<BackupCode> unused = (await codeStore.GetConfirmedAsync(user.Id, cancellationToken))
            .Where(c => c.UsedAt is null)
            .ToList();

        BackupCode? match = unused.FirstOrDefault(c => VerificationCodeHasher.AreEqual(c.CodeHash, hash));
        if (match is null || !await codeStore.TryMarkUsedAsync(match.Id, nowUtc, cancellationToken))
        {
            return null;
        }

        // SQL bellekteki nesneyi değiştirmez; elle yazılmazsa aynı istekteki durum sorgusu kodu hâlâ kullanılmamış sayar
        match.UsedAt = nowUtc;
        return unused.Count - 1;
    }

    public async Task<BackupCodeStatus> GetStatusAsync(Guid userId, CancellationToken cancellationToken)
    {
        IReadOnlyList<BackupCode> codes = await codeStore.GetConfirmedAsync(userId, cancellationToken);
        int remaining = codes.Count(c => c.UsedAt is null);
        bool requiresSetup = codes.Count == 0;

        return new BackupCodeStatus(CodeCount, remaining, requiresSetup, IsLow: !requiresSetup && remaining <= LowThreshold);
    }

    // "abcd-2345", "ABCD 2345" ve "ABCD2345" aynı koddur
    private static string Normalize(string input)
    {
        return input.Trim().Replace("-", string.Empty).Replace(" ", string.Empty).ToUpperInvariant();
    }

    private static string Format(string code)
    {
        return $"{code[..4]}-{code[4..]}";
    }

    private static List<string> GenerateDistinctCodes()
    {
        var codes = new HashSet<string>();
        while (codes.Count < CodeCount)
        {
            codes.Add(RandomNumberGenerator.GetString(Alphabet, CodeLength));
        }

        return codes.ToList();
    }
}

// Yeni kodlar: Codes sadece cevapta döner, hiçbir yerde saklanmaz
public record NewBackupCodes(Guid BatchId, IReadOnlyList<string> Codes);