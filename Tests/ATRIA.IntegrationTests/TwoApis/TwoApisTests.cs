using ATRIA.Application.Contracts.Infrastructure;
using ATRIA.Application.Features.Auth.Results;
using ATRIA.Domain.Constants;
using ATRIA.Domain.Enums;
using ATRIA.IntegrationTests.Setup;
using Microsoft.Extensions.DependencyInjection;
using System.Net;

namespace ATRIA.IntegrationTests.TwoApis;

// İki API tek uygulama gibi davranmalı: aralarındaki ortak bilgi Redis'te.
// Bu testler Redis'i de sınar: API'ler kendi belleğini kullansaydı hepsi kalırdı.
public class TwoApisTests(AtriaFixture atria)
{
    [Fact]
    public async Task LoginLimit_IsCountedAcrossBothApis()
    {
        TestCompany company = await atria.CreateCompanyAsync();
        TestPerson nobody = await company.AddPersonAsync() with { LoginName = "olmayan.kisi" };
        var onFirst = new Visitor(atria.Api);
        Visitor onSecond = onFirst.MoveTo(atria.SecondApi);

        // Sınır IP başına dakikada 10: 5'i birinci API'ye, 5'i ikinciye
        for (int attempt = 0; attempt < 5; attempt++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await onFirst.SendPasswordAsync(nobody)).Status);
            Assert.Equal(HttpStatusCode.Unauthorized, (await onSecond.SendPasswordAsync(nobody)).Status);
        }

        // 11. istek hangi API'ye giderse gitsin durur; başka bir IP etkilenmez
        Assert.Equal(HttpStatusCode.TooManyRequests, (await onFirst.SendPasswordAsync(nobody)).Status);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await onSecond.SendPasswordAsync(nobody)).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await new Visitor(atria.SecondApi).SendPasswordAsync(nobody)).Status);
    }

    [Fact]
    public async Task AccountClosedOnOneApi_LosesItsSessionOnTheOther()
    {
        TestCompany company = await atria.CreateCompanyAsync();
        TestPerson person = await company.AddPersonAsync();
        Visitor humanResources = await atria.LogInAsync(await company.AddPersonAsync(RoleNames.HumanResources, "gul.kara"));

        // Token'ı birinci API verdi, ikinci API de tanıyor
        Visitor onSecond = (await atria.LogInAsync(person)).MoveTo(atria.SecondApi);
        Assert.Equal(HttpStatusCode.OK, await onSecond.OpenAsync("/api/profile"));

        // İK hesabı birinci API'de kapatıyor
        ApiResponse<object> closed = await humanResources.PostAsync<object>($"/api/people/{person.Id}/close");
        Assert.Equal(HttpStatusCode.OK, closed.Status);

        Assert.Equal(HttpStatusCode.Unauthorized, await onSecond.OpenAsync("/api/profile"));
    }

    [Fact]
    public async Task PersonOnOneApi_IsSeenOnlineByPersonOnTheOther()
    {
        TestCompany company = await atria.CreateCompanyAsync();
        TestPerson ayse = await company.AddPersonAsync(loginName: "ayse.kaya");
        TestPerson ahmet = await company.AddPersonAsync(loginName: "ahmet.yilmaz");
        LoginResult ayseSession = await new Visitor(atria.Api).LogInAsync(ayse);
        LoginResult ahmetSession = await new Visitor(atria.Api).LogInAsync(ahmet);

        // Ayşe birinci API'ye bağlı. Kendi sinyali gelince dinlemeye hazır demektir.
        await using LiveConnection aysesTab = await LiveConnection.OpenAsync(atria.Api, ayseSession.AccessToken);
        await aysesTab.WaitForAsync(ayse.Id, PresenceStatus.Available);

        // Ahmet ikinci API'ye bağlanıyor ve ayrılıyor: Ayşe ikisini de görüyor
        await using (await LiveConnection.OpenAsync(atria.SecondApi, ahmetSession.AccessToken))
        {
            await aysesTab.WaitForAsync(ahmet.Id, PresenceStatus.Available);
        }

        await aysesTab.WaitForAsync(ahmet.Id, PresenceStatus.Offline);
    }

    [Fact]
    public async Task Duty_BelongsToOneApi_UntilItIsReleased()
    {
        // Servisleri tek API kontrol eder (nöbetçi); mühendislikteki adı distributed lock
        const string duty = "test:duty";
        TimeSpan lifetime = TimeSpan.FromMinutes(1);
        ISharedStore first = atria.Api.Services.GetRequiredService<ISharedStore>();
        ISharedStore second = atria.SecondApi.Services.GetRequiredService<ISharedStore>();

        Assert.True(await first.TryHoldAsync(duty, "api-1", lifetime));
        Assert.False(await second.TryHoldAsync(duty, "api-2", lifetime));

        await first.RemoveAsync(duty);
        Assert.True(await second.TryHoldAsync(duty, "api-2", lifetime));
    }
}