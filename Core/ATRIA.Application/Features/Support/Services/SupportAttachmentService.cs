using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Messaging.Commands;
using ATRIA.Application.Features.Messaging.Results;
using ATRIA.Application.Features.Support.Helpers;
using ATRIA.Application.Helpers;
using ATRIA.Domain.Entities;

namespace ATRIA.Application.Features.Support.Services;

// Destek dosyaları. Sohbetteki yolla aynı: tarayıcı dosyayı doğrudan S3'ün geçici klasörüne yükler, mesaj gönderilirken
// gerçek boyutu ve ilk baytları kontrol edilip kalıcı klasöre taşınır.
// Geçici klasör "chat-pending/" altında: gönderilmeyen dosyaları silen S3 yaşam döngüsü kuralı burada da geçerli.
public class SupportAttachmentService(IChatAttachmentStorage storage)
{
    private const int SignatureBytes = 16;

    public async Task<UploadUrlResult> CreateUploadUrlAsync(Guid userId, string contentType)
    {
        Guid uploadId = Guid.CreateVersion7();
        string url = await storage.CreateUploadUrlAsync(PendingKey(userId, uploadId, contentType), contentType, FileLimits.ChatUploadUrlLifetime);

        return new UploadUrlResult(uploadId, url, DateTime.UtcNow.Add(FileLimits.ChatUploadUrlLifetime));
    }

    // Önce hepsi kontrol edilir, sonra taşınır: biri hatalıysa hiçbiri taşınmaz. Error doluysa liste boştur.
    public async Task<(List<SupportAttachment> Attachments, string? Error)> PrepareAsync(
        IReadOnlyList<AttachmentInput>? files, Guid userId, Guid ticketId, CancellationToken cancellationToken)
    {
        if (files is null || files.Count == 0)
        {
            return ([], null);
        }

        var checkedFiles = new List<(AttachmentInput File, long Size)>();
        foreach (AttachmentInput file in files)
        {
            // Yolu API kurar, içinde yükleyenin Id'si var: başkasının yüklediği dosya kullanılamaz
            string pendingKey = PendingKey(userId, file.UploadId, file.ContentType);

            StoredObjectInfo? info = await storage.GetInfoAsync(pendingKey, cancellationToken);
            if (info is null)
            {
                return ([], $"'{file.FileName}' yüklenmemiş ya da süresi dolmuş. Tekrar yükleyin.");
            }

            if (info.SizeInBytes > SupportRules.MaxFileSizeBytes)
            {
                await storage.DeleteAsync(pendingKey, cancellationToken);
                return ([], $"'{file.FileName}' 10 MB'tan büyük.");
            }

            byte[] header = await storage.ReadHeaderAsync(pendingKey, SignatureBytes, cancellationToken);
            if (!FileSignatures.Matches(header, file.ContentType))
            {
                await storage.DeleteAsync(pendingKey, cancellationToken);
                return ([], $"'{file.FileName}' göründüğü türde bir dosya değil.");
            }

            checkedFiles.Add((file, info.SizeInBytes));
        }

        var attachments = new List<SupportAttachment>();
        foreach (var (file, size) in checkedFiles)
        {
            var attachment = new SupportAttachment
            {
                FileName = Path.GetFileName(file.FileName),
                ContentType = file.ContentType,
                SizeInBytes = size
            };
            attachment.StorageKey = $"support/{ticketId}/{attachment.Id}{ChatFileTypes.GetExtension(file.ContentType)}";

            await storage.MoveAsync(PendingKey(userId, file.UploadId, file.ContentType), attachment.StorageKey, cancellationToken);
            attachments.Add(attachment);
        }

        return (attachments, null);
    }

    // Veritabanına yazılamadıysa taşınan dosyalar sahipsiz kalmasın
    public async Task DeleteAsync(IEnumerable<SupportAttachment> attachments)
    {
        foreach (SupportAttachment attachment in attachments)
        {
            await storage.DeleteAsync(attachment.StorageKey, CancellationToken.None);
        }
    }

    public async Task<string> GetUrlAsync(SupportAttachment attachment)
    {
        return await storage.GetDownloadUrlAsync(attachment.StorageKey, attachment.FileName, FileLimits.ChatLinkLifetime);
    }

    private static string PendingKey(Guid userId, Guid uploadId, string contentType)
    {
        return $"chat-pending/support/{userId}/{uploadId}{ChatFileTypes.GetExtension(contentType)}";
    }
}