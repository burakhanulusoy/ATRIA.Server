using ATRIA.Application.Base;
using ATRIA.Application.Constants;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.CompanySettings.Services;
using ATRIA.Application.Features.Meetings.Queries;
using ATRIA.Application.Features.Meetings.Results;
using ATRIA.Application.Features.Meetings.Services;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.Meetings.Handlers;

// Tutanak PDF'i: panelle AYNI içerik (aynı yetki kuralı), üstte şirket logosu
public class ExportMeetingMinutesHandler(
    MeetingHistoryAccess historyAccess,
    MeetingMinutesBuilder minutesBuilder,
    IRepository<Company> companyRepository,
    CompanyLogoLoader logoLoader,
    IMeetingMinutesPdfRenderer pdfRenderer) : IRequestHandler<ExportMeetingMinutesQuery, BaseResult<ExportFileResult>>
{
    public async Task<BaseResult<ExportFileResult>> Handle(ExportMeetingMinutesQuery request, CancellationToken cancellationToken)
    {
        MeetingMinutesAccess access = await historyAccess.LoadEndedMeetingAsync(request.Id);
        if (!access.IsAllowed)
        {
            return access.ToFailure<ExportFileResult>();
        }

        Company? company = await companyRepository.GetByIdAsync(access.Viewer.CompanyId);
        if (company is null)
        {
            return BaseResult<ExportFileResult>.NotFound("Şirket bulunamadı.");
        }

        MeetingMinutesResult minutes = await minutesBuilder.BuildAsync(access.Meeting, access.Viewer, cancellationToken);
        byte[]? logo = await logoLoader.LoadEmbeddableAsync(company, cancellationToken);
        DateTime generatedAt = AppTimeZone.ToTurkeyTime(DateTime.UtcNow);

        byte[] content = pdfRenderer.Render(new MeetingMinutesDocument(company.Name, logo, generatedAt, minutes));

        // Dosya adında Türkçe karakter ve toplantı başlığı yok: her sistemde sorunsuz, başlık dosya adından sızmaz
        DateTime startedAt = AppTimeZone.ToTurkeyTime(minutes.StartedAt);
        string fileName = $"Tutanak_{company.Code}_{startedAt:yyyy-MM-dd_HHmm}.pdf";

        return BaseResult<ExportFileResult>.Success(new ExportFileResult(content, fileName, FileContentTypes.Pdf));
    }
}