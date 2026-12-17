using ATRIA.Application.Base;
using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.AuditLogs.Services;
using ATRIA.Application.Features.Reports.Helpers;
using ATRIA.Application.Features.Reports.Queries;
using ATRIA.Application.Features.Reports.Results;
using ATRIA.Application.Features.Reports.Services;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Entities;
using MediatR;

namespace ATRIA.Application.Features.Reports.Handlers;

// Yöneticinin kişi raporu: Raporum ile AYNI hesap (PersonalReportBuilder). Bugünün akışı yok (o ayrı uç, sadece kişinin kendisi).
// Yetki PersonReportAccess'te; başkasının raporunda izin türleri gizli (ReportPrivacy).
public class GetPersonReportHandler(
    ICurrentUserService currentUser,
    IRepository<Company> companyRepository,
    PersonReportAccess access,
    PersonalReportBuilder reportBuilder,
    IAuditLog auditLog,
    IAuditLogStore auditLogStore) : IRequestHandler<GetPersonReportQuery, BaseResult<PersonalReportResult>>
{
    private static readonly TimeSpan ViewRepeatWindow = TimeSpan.FromMinutes(15);

    public async Task<BaseResult<PersonalReportResult>> Handle(GetPersonReportQuery request, CancellationToken cancellationToken)
    {
        ReportPeriodError? periodError = ReportPeriod.TryResolve(request.From, request.To, out DateOnly from, out DateOnly to);
        if (periodError is not null)
        {
            return BaseResult<PersonalReportResult>.Fail(periodError.PropertyName, periodError.Message, ErrorType.Validation);
        }

        Company? company = await companyRepository.GetByIdAsync(currentUser.CompanyId!.Value);
        if (company is null)
        {
            return BaseResult<PersonalReportResult>.NotFound("Şirket bulunamadı.");
        }

        PersonReportAccessResult target = await access.ResolveAsync(company.Id, request.UserId, cancellationToken);
        if (!target.IsAllowed)
        {
            return target.ToFailure<PersonalReportResult>();
        }

        PersonalReportResult result = await reportBuilder.BuildAsync(company, request.UserId, from, to, cancellationToken);
        if (!target.IsSelf)
        {
            ReportPrivacy.HideLeaveTypes(result);
            await AddViewRecordAsync(target.Person!, request.UserId, from, to, cancellationToken);
        }

        return BaseResult<PersonalReportResult>.Success(result);
    }

    // Ekran dönem değiştikçe tekrar istek atar: aynı kişi aynı raporu 15 dakika içinde tekrar açtıysa yeni kayıt yok.
    // Kayıt yazılamazsa rapor gösterilmez (servis kaydı kendisi yazar).
    private async Task AddViewRecordAsync(ReportPersonRow person, Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        DateTime since = DateTime.UtcNow - ViewRepeatWindow;
        bool viewedRecently = await auditLogStore.ExistsSinceByActorAsync(
            AuditEvents.PersonReportViewed.Code, since, currentUser.UserId!.Value, userId, cancellationToken);
        if (viewedRecently)
        {
            return;
        }

        await auditLog.AddAndSaveAsync(ReportAuditEntries.ForPerson(
            AuditEvents.PersonReportViewed, userId, $"{person.FirstName} {person.LastName}", person.DepartmentName, from, to), cancellationToken);
    }
}