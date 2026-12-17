using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Helpers;
using ATRIA.Application.Features.AuditLogs.Models;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.People.Commands;
using ATRIA.Application.Helpers;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace ATRIA.Application.Features.People.Handlers;

public class UploadEmployeeDocumentHandler(
    UserManager<AppUser> userManager,
    IRepository<EmployeeDocument> documentRepository,
    IDocumentStorage documentStorage,
    IUnitOfWork unitOfWork,
    IAuditLog auditLog, AuditPersonDescriber personDescriber,
    ICurrentUserService currentUser) : IRequestHandler<UploadEmployeeDocumentCommand, BaseResult<Guid>>
{
    public async Task<BaseResult<Guid>> Handle(UploadEmployeeDocumentCommand request, CancellationToken cancellationToken)
    {
        // 1) Kişi bu şirketin mi? (elle kontrol)
        AppUser? user = await userManager.FindByIdAsync(request.UserId.ToString());
        if (user is null || user.CompanyId is null || user.CompanyId != currentUser.CompanyId)
        {
            return BaseResult<Guid>.NotFound("Kişi bulunamadı.");
        }

        if (user.Status == AccountStatus.Closed)
        {
            return BaseResult<Guid>.Conflict("Kapatılmış bir hesaba belge yüklenemez.");
        }

        // 2) İçerik gerçekten PDF/JPG/PNG mi? (dosya imzası; fotoğraf adımındaki yardımcı)
        if (!await FileSignatures.MatchesContentTypeAsync(request.Content, request.ContentType, cancellationToken))
        {
            return BaseResult<Guid>.Fail("ContentType", "Dosya geçerli bir PDF, JPG veya PNG değil.", ErrorType.Validation);
        }

        // 3) Değiştirilecek eski belge: aynı türde GÜNCEL belge (sertifikada birden fazla olabileceği için aranmaz).
        // GetFirstAsync takip edilen (tracked) nesne döner; IsCurrent değişikliği SaveChanges'te kaydedilir.
        EmployeeDocument? previous = null;
        if (!DocumentTypeRules.AllowsMultiple(request.Type))
        {
            previous = await documentRepository.GetFirstAsync(d =>
                d.UserId == user.Id && d.Type == request.Type && d.IsCurrent);
        }

        // 4) ÖNCE dosyayı S3'e yükle, SONRA veritabanına yaz
        string storageKey = await documentStorage.UploadAsync(user.CompanyId.Value, user.Id, request.Content, request.ContentType, cancellationToken);

        var document = new EmployeeDocument
        {
            CompanyId = user.CompanyId.Value,
            UserId = user.Id,
            Type = request.Type,
            // Path.GetFileName: bazı tarayıcılar "C:\Users\...\dosya.pdf" gibi tam yol gönderebilir; sadece adı alıyoruz
            FileName = Path.GetFileName(request.FileName),
            ContentType = request.ContentType,
            SizeInBytes = request.SizeInBytes,
            StorageKey = storageKey,
            ExpiresOn = request.ExpiresOn,
            IsCurrent = true,
            UploadedById = currentUser.UserId!.Value
        };

        // 5) Eski belge geçmişe alınır (silinmez), yenisi eklenir. Tek SaveChanges: ikisi birlikte kaydedilir.
        try
        {
            if (previous is not null)
            {
                previous.IsCurrent = false;
            }

            documentRepository.Add(document);


            // İşlem kaydı: belgeyle aynı SaveChanges'te yazılır
            await auditLog.AddAsync(new AuditEntry
            {
                Event = AuditEvents.DocumentUploaded,
                TargetType = AuditTargetType.Person,
                TargetId = user.Id,
                TargetName = user.FullName,
                TargetDetail = await personDescriber.DescribeAsync(user),
                Summary = DocumentTypeNames.Get(document.Type),
                Details = BuildAuditDetails(document, previous is not null)
            }, cancellationToken);

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Veritabanına yazılamadıysa S3'teki dosya sahipsiz kalmasın; sonra hatayı olduğu gibi yukarı fırlat
            // ("throw;" orijinal hatayı ve yerini korur, GlobalExceptionHandler yakalar).
            await documentStorage.DeleteAsync(storageKey, cancellationToken);
            throw;
        }

        return BaseResult<Guid>.Success(document.Id);
    }


    // Belge türü, dosya adı, varsa geçerlilik tarihi ve eskisinin yerine mi geldiği
    private static List<AuditLogDetail> BuildAuditDetails(EmployeeDocument document, bool replacedPrevious)
    {
        var details = new List<AuditLogDetail>
        {
            new() { Label = "Belge", Value = DocumentTypeNames.Get(document.Type) },
            new() { Label = "Dosya", Value = document.FileName }
        };

        if (document.ExpiresOn.HasValue)
        {
            details.Add(new AuditLogDetail { Label = "Geçerlilik", Value = AuditValueFormat.Date(document.ExpiresOn)! });
        }

        if (replacedPrevious)
        {
            details.Add(new AuditLogDetail { Label = "Önceki belge", Value = "Geçmişe alındı" });
        }

        return details;
    }
}