using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Domain.Enums;
using ATRIA.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using NpgsqlTypes;

namespace ATRIA.Persistence.Seeds;

// SADECE GELİŞTİRME: yük testinin mesajları (LoadTestDataService çağırır).
//
// COPY nedir? PostgreSQL'in toplu yükleme yolu: satırlar tek tek INSERT edilmez, tek akışta gönderilir.
// Milyonlarca satırda EF Core'dan kat kat hızlıdır. EF Core'u atladığı için AuditInterceptor çalışmaz,
// CreatedAt'i burada kendimiz veririz (mesajların 2 yıla yayılması için zaten gerekli).
public class LoadTestMessageWriter(AppDbContext context, IMessageEncryptor encryptor, ILogger<LoadTestMessageWriter> logger)
{
    private const int BatchSize = 100_000;

    // "Sequence" yazılmaz: sıra numarasını PostgreSQL verir
    private const string CopyCommand = """
        COPY "Messages" ("Id", "CompanyId", "ConversationId", "SenderId", "Kind", "Content", "IsEncrypted", "CreatedAt", "IsDeleted")
        FROM STDIN (FORMAT BINARY)
        """;

    private static readonly string[] Sentences =
    [
        "Merhaba, dün konuştuğumuz konuya baktım.",
        "Raporu akşama kadar gönderebilirim.",
        "Toplantı saat 14.00'e alındı, bilgin olsun.",
        "Bu haliyle bana uygun görünüyor.",
        "Müşteri geri dönüş yaptı, küçük bir düzeltme istiyor.",
        "Dosyanın son halini klasöre koydum.",
        "Yarın izinliyim, acil bir şey olursa yazabilirsin.",
        "Teşekkürler, eline sağlık.",
        "Bir sorum olacaktı, müsait olunca yazar mısın?",
        "Teklifi güncelledim, fiyatlar yeni listeye göre.",
        "Testler bitti, bir hata dışında sorun yok.",
        "Haftalık planı pazartesi sabahı netleştirelim.",
        "Fatura muhasebeye iletildi.",
        "Sunumun ilk üç sayfası hazır, kalanını yarın bitiriyorum.",
        "Tamamdır, not aldım.",
        "Bu konuda karar vermeden önce ekibe de soralım."
    ];

    // Mesajlar tarih sırasıyla ve sohbetler karışık yazılır: gerçek hayatta da tabloya böyle düşerler.
    // Sohbet sohbet yazsaydık aynı sohbetin mesajları diskte yan yana durur, ölçüm olduğundan hızlı çıkardı.
    public async Task WriteAsync(
        IReadOnlyList<LoadTestConversation> conversations,
        int messageCount,
        DateTime fromUtc,
        DateTime toUtc,
        Random random,
        CancellationToken cancellationToken)
    {
        double[] cumulativeShares = CumulativeShares(conversations);
        TimeSpan step = (toUtc - fromUtc) / messageCount;
        var connection = (NpgsqlConnection)context.Database.GetDbConnection();   // Açık işlemin (transaction) bağlantısı

        for (int written = 0; written < messageCount; written += BatchSize)
        {
            int batchEnd = Math.Min(written + BatchSize, messageCount);

            await using NpgsqlBinaryImporter importer = await connection.BeginBinaryImportAsync(CopyCommand, cancellationToken);
            importer.Timeout = TimeSpan.FromMinutes(10);

            for (int index = written; index < batchEnd; index++)
            {
                LoadTestConversation conversation = PickByShare(conversations, cumulativeShares, random);
                await WriteRowAsync(importer, conversation, fromUtc + step * index, random, cancellationToken);
            }

            await importer.CompleteAsync(cancellationToken);   // Çağrılmazsa bu parça geri alınır
            logger.LogInformation("Yük testi: {Written} / {Total} mesaj yazıldı", batchEnd, messageCount);
        }
    }

    // Sohbetlerin son mesaj zamanı ve herkesin nereye kadar okuduğu. Sıra numaraları mesajlar yazılınca belli olur.
    // Üyelerin %70'i hepsini okumuş, %25'inin 20, %5'inin 2.000 okunmamış mesajı var (sohbet kısaysa hepsi okunmamış).
    public async Task SetReadPositionsAsync(CancellationToken cancellationToken)
    {
        await context.Database.ExecuteSqlRawAsync("""
            UPDATE "Conversations" AS c
            SET "LastMessageAt" = last."CreatedAt"
            FROM (SELECT "ConversationId", MAX("CreatedAt") AS "CreatedAt" FROM "Messages" GROUP BY "ConversationId") AS last
            WHERE last."ConversationId" = c."Id"
            """, cancellationToken);

        await context.Database.ExecuteSqlRawAsync("""
            WITH numbered AS (
                SELECT "ConversationId", "Sequence",
                       ROW_NUMBER() OVER (PARTITION BY "ConversationId" ORDER BY "Sequence" DESC) AS position
                FROM "Messages"
            ),
            target AS (
                SELECT "Id", "ConversationId",
                       CASE WHEN bucket < 70 THEN 1 WHEN bucket < 95 THEN 21 ELSE 2001 END AS position
                FROM (SELECT "Id", "ConversationId", (hashtext("Id"::text) & 2147483647) % 100 AS bucket
                      FROM "ConversationMembers") AS members
            )
            UPDATE "ConversationMembers" AS m
            SET "LastReadSequence" = numbered."Sequence"
            FROM target
            JOIN numbered ON numbered."ConversationId" = target."ConversationId" AND numbered.position = target.position
            WHERE m."Id" = target."Id" AND numbered.position IN (1, 21, 2001)
            """, cancellationToken);
    }

    private async Task WriteRowAsync(
        NpgsqlBinaryImporter importer,
        LoadTestConversation conversation,
        DateTime createdAt,
        Random random,
        CancellationToken cancellationToken)
    {
        string text = CreateText(random);
        Guid senderId = conversation.SenderIds[random.Next(conversation.SenderIds.Length)];

        // Sütun sırası CopyCommand ile aynı olmalı
        await importer.StartRowAsync(cancellationToken);
        await importer.WriteAsync(Guid.CreateVersion7(new DateTimeOffset(createdAt)), NpgsqlDbType.Uuid, cancellationToken);
        await importer.WriteAsync(conversation.CompanyId, NpgsqlDbType.Uuid, cancellationToken);
        await importer.WriteAsync(conversation.Id, NpgsqlDbType.Uuid, cancellationToken);
        await importer.WriteAsync(senderId, NpgsqlDbType.Uuid, cancellationToken);
        await importer.WriteAsync(nameof(MessageKind.User), NpgsqlDbType.Varchar, cancellationToken);
        await importer.WriteAsync(conversation.IsEncrypted ? encryptor.Encrypt(text, conversation.Id) : text, NpgsqlDbType.Text, cancellationToken);
        await importer.WriteAsync(conversation.IsEncrypted, NpgsqlDbType.Boolean, cancellationToken);
        await importer.WriteAsync(createdAt, NpgsqlDbType.TimestampTz, cancellationToken);
        await importer.WriteAsync(false, NpgsqlDbType.Boolean, cancellationToken);
    }

    // 1-3 cümle
    private static string CreateText(Random random)
    {
        int count = random.Next(1, 4);
        return string.Join(' ', Enumerable.Range(0, count).Select(_ => Sentences[random.Next(Sentences.Length)]));
    }

    // Paylar üst üste toplanır (10, 25, 27...). 0 ile toplam arasında rastgele bir sayı hangi aralığa düşerse o sohbet seçilir;
    // payı büyük olanın aralığı geniştir, daha sık seçilir.
    private static double[] CumulativeShares(IReadOnlyList<LoadTestConversation> conversations)
    {
        var shares = new double[conversations.Count];
        double total = 0;
        for (int index = 0; index < conversations.Count; index++)
        {
            total += conversations[index].MessageShare;
            shares[index] = total;
        }

        return shares;
    }

    private static LoadTestConversation PickByShare(IReadOnlyList<LoadTestConversation> conversations, double[] cumulativeShares, Random random)
    {
        int index = Array.BinarySearch(cumulativeShares, random.NextDouble() * cumulativeShares[^1]);
        if (index < 0)
        {
            index = ~index;   // Bulunamayınca BinarySearch, kendinden büyük ilk elemanın yerini ters çevirip verir
        }

        return conversations[Math.Min(index, conversations.Count - 1)];
    }
}

// Mesaj yazılacak sohbet. MessageShare: bu sohbete düşecek yaklaşık mesaj sayısı.
public record LoadTestConversation(Guid Id, Guid CompanyId, bool IsEncrypted, Guid[] SenderIds, double MessageShare);