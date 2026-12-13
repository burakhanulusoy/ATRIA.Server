using ATRIA.Application.Contracts.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace ATRIA.Application.Extensions;

// Arka plan işlerinde bir işi BİR şirketin kapsamında çalıştırır (IBackgroundCompanyScope'a bak).
// Örnek:
//   await scopeFactory.RunForCompanyAsync(companyId, async services =>
//   {
//       IMediator mediator = services.GetRequiredService<IMediator>();
//       await mediator.Send(new AddTurkeyHolidaysCommand(2027));   // Handler token'daki şirketle çalışır gibi çalışır
//   });
// Her çağrı YENİ bir kapsam açar: DbContext, repository'ler ve şirket bilgisi o şirkete özel olur, iş bitince atılır.
public static class CompanyScopeExtensions
{
    public static async Task RunForCompanyAsync(this IServiceScopeFactory scopeFactory, Guid companyId, Func<IServiceProvider, Task> work)
    {
        await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();

        scope.ServiceProvider.GetRequiredService<IBackgroundCompanyScope>().Enter(companyId);

        await work(scope.ServiceProvider);
    }
}