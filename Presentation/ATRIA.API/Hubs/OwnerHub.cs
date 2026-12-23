using ATRIA.API.Authorization;
using ATRIA.Application.Contracts.Realtime;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ATRIA.API.Hubs;

// Uygulama sahibinin canlı bağlantısı. Adres: /hubs/owner. Sadece dinler; tarayıcının çağıracağı metot yok.
// AppHub'a giremez: o bağlantı şirkete bağlı (CompanyUser), uygulama sahibinin şirketi yok.
// Token'ın süresi dolunca bağlantı kapanır (Program.cs); Angular yeni token'la yeniden bağlanır.
[Authorize(Policy = Policies.AppOwner)]
public class OwnerHub : Hub<IOwnerClient>
{
}