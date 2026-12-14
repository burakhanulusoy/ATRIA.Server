using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Contracts.Persistence;
using ATRIA.Application.Features.Calls.Services;
using ATRIA.Domain.Entities;
using ATRIA.Domain.Enums;

namespace ATRIA.Application.Features.Calls.Jobs;

// Hangfire GECİKMELİ işi: arama başladıktan 45 saniye sonra BİR KEZ çalışır (zamanlayan: StartCallHandler).
// Angular'ın 30 saniye sayacının yedeği: arayanın sekmesi kapandıysa arama sonsuza kadar "çalıyor" kalmasın.
// Arama açıldıysa ya da bittiyse hiçbir şey yapmaz.
public class CallRingTimeoutJob(
    IBackgroundCompanyScope companyScope,
    IRepository<Call> callRepository,
    CallFinisher callFinisher)
{
    public async Task RunAsync(Guid companyId, Guid callId, CancellationToken cancellationToken)
    {
        // Token yok: sorgular bu şirketin kapsamında çalışsın
        companyScope.Enter(companyId);

        Call? call = await callRepository.GetByIdAsync(callId);
        if (call is null || call.Status != CallStatus.Ringing)
        {
            return;
        }

        await callFinisher.FinishAsync(call, CallEndReason.NoAnswer, endedById: null, cancellationToken);
    }
}