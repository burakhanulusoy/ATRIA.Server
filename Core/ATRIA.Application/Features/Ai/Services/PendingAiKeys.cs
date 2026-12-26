using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Ai.Models;
using System.Text.Json;

namespace ATRIA.Application.Features.Ai.Services;

// Denenmiş ama SMS kodu henüz yazılmamış yeni anahtarlar. Onaylanmayan anahtar veritabanına hiç yazılmaz; 10 dakika ortak
// bellekte (ISharedStore) ve ŞİFRELİ durur, sonra kendiliğinden silinir. Ortak olduğu için kodu başka bir API de onaylayabilir.
public class PendingAiKeys(ISharedStore store)
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    // Kişinin önceki bekleyen anahtarının yerine geçer
    public async Task SetAsync(Guid userId, PendingAiKey key)
    {
        await store.SetAsync(KeyFor(userId), JsonSerializer.Serialize(key), Lifetime);
    }

    // null: hiç eklenmedi ya da 10 dakika doldu
    public async Task<PendingAiKey?> GetAsync(Guid userId)
    {
        string? json = await store.GetAsync(KeyFor(userId));
        return json is null ? null : JsonSerializer.Deserialize<PendingAiKey>(json);
    }

    public async Task RemoveAsync(Guid userId)
    {
        await store.RemoveAsync(KeyFor(userId));
    }

    private static string KeyFor(Guid userId)
    {
        return $"pending-ai-key:{userId:N}";
    }
}