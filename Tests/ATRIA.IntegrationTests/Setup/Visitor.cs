using ATRIA.Application.Base;
using ATRIA.Application.Features.Auth.Commands;
using ATRIA.Application.Features.Auth.Results;
using ATRIA.Application.Features.Notifications.Results;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ATRIA.IntegrationTests.Setup;

// Bir tarayıcı: Postman'de elle yaptığımız istekleri atar. Her ziyaretçinin IP adresi ayrıdır, yoksa bütün testler
// aynı kişiden geliyormuş gibi istek sınırına (dakikada 10 giriş) takılırdı.
public sealed class Visitor
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }   // API enum'ları metin olarak yazar: "Sent"
    };

    private static int lastAddress;

    private readonly AtriaApi api;
    private readonly string address;
    private readonly HttpClient client;

    // passesBotCheck: false ise istekte Turnstile token'ı olmaz (tarayıcı kullanmayan bir bot gibi)
    public Visitor(AtriaApi api, bool passesBotCheck = true) : this(api, NextAddress(), passesBotCheck)
    {
    }

    private Visitor(AtriaApi api, string address, bool passesBotCheck)
    {
        this.api = api;
        this.address = address;

        // https: canlıdaki gibi; http ile gelen istek https'e yönlendirilirdi
        client = api.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });

        client.DefaultRequestHeaders.Add("X-Forwarded-For", address);   // Canlıda bunu yönlendirici (ATRIA.Gateway) yazar
        if (passesBotCheck)
        {
            client.DefaultRequestHeaders.Add("X-Turnstile-Token", "insan");
        }
    }

    // Aynı kişi, aynı IP ve token; ama yönlendirici isteği bu kez diğer API'ye verdi
    public Visitor MoveTo(AtriaApi otherApi)
    {
        var moved = new Visitor(otherApi, address, passesBotCheck: true);
        moved.client.DefaultRequestHeaders.Authorization = client.DefaultRequestHeaders.Authorization;
        return moved;
    }

    // Bundan sonraki istekler bu token'la gider
    public void UseToken(string accessToken)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
    }

    // Sayfayı açmayı dener, sadece durum kodunu döner
    public async Task<HttpStatusCode> OpenAsync(string path)
    {
        using HttpResponseMessage response = await client.GetAsync(path);
        return response.StatusCode;
    }

    public async Task<ApiResponse<T>> GetAsync<T>(string path)
    {
        using HttpResponseMessage response = await client.GetAsync(path);
        return await ReadAsync<T>(response);
    }

    public async Task<ApiResponse<T>> PostAsync<T>(string path, object? body = null)
    {
        using HttpContent? content = body is null ? null : JsonContent.Create(body, body.GetType(), options: Json);
        using HttpResponseMessage response = await client.PostAsync(path, content);
        return await ReadAsync<T>(response);
    }

    public async Task<ApiResponse<T>> PutAsync<T>(string path, object body)
    {
        using HttpContent content = JsonContent.Create(body, body.GetType(), options: Json);
        using HttpResponseMessage response = await client.PutAsync(path, content);
        return await ReadAsync<T>(response);
    }

    // Zildeki bildirimler, en yeni üstte
    public async Task<IReadOnlyList<NotificationResult>> OpenBellAsync()
    {
        ApiResponse<NotificationListResult> bell = await GetAsync<NotificationListResult>("/api/notifications");
        return bell.Data.Items;
    }

    // Dosya yükler (form-data). contentType: tarayıcının SÖYLEDİĞİ tür; dosyanın içi başka bir şey olabilir.
    public async Task<ApiResponse<T>> UploadAsync<T>(
        string path, byte[] file, string fileName, string contentType, string fieldName, string fieldValue)
    {
        var fileContent = new ByteArrayContent(file);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);

        using var form = new MultipartFormDataContent();
        form.Add(fileContent, "file", fileName);
        form.Add(new StringContent(fieldValue), fieldName);

        using HttpResponseMessage response = await client.PostAsync(path, form);
        return await ReadAsync<T>(response);
    }

    // ---------- GİRİŞ ----------

    // 1. adım: şirket kodu, kullanıcı adı ve şifre. password verilmezse kişinin kendi şifresi.
    public Task<ApiResponse<LoginResult>> SendPasswordAsync(TestPerson person, string? password = null)
    {
        return PostAsync<LoginResult>("/api/auth/login", new LoginCommand
        {
            CompanyCode = person.CompanyCode,
            LoginName = person.LoginName,
            Password = password ?? person.Password
        });
    }

    // 2. adım: telefona gelen kod
    public Task<ApiResponse<LoginResult>> SendCodeAsync(string loginTicket, string code)
    {
        return PostAsync<LoginResult>("/api/auth/login/verify", new VerifyLoginCodeCommand(loginTicket, code));
    }

    // İki adım birden; sonraki istekler bu kişinin token'ıyla gider
    public async Task<LoginResult> LogInAsync(TestPerson person)
    {
        ApiResponse<LoginResult> firstStep = await SendPasswordAsync(person);
        ApiResponse<LoginResult> secondStep = await SendCodeAsync(firstStep.Data.TwoFactor!.LoginTicket, ReadPhone(person));

        UseToken(secondStep.Data.AccessToken);
        return secondStep.Data;
    }

    // "Bu cihaza 30 gün güven": tarayıcı anahtarı saklar ve sonraki isteklerde gönderir
    public void RememberDevice(string deviceToken)
    {
        client.DefaultRequestHeaders.Add("X-Trusted-Device", deviceToken);
    }

    // Kişinin telefonuna gelen son kod
    public string ReadPhone(TestPerson person)
    {
        return api.Codes.FindLastCode(person.PhoneNumber) ?? throw new InvalidOperationException("Bu telefona kod gelmedi.");
    }

    private static async Task<ApiResponse<T>> ReadAsync<T>(HttpResponseMessage response)
    {
        string text = await response.Content.ReadAsStringAsync();
        BaseResult<T>? body = text.Length == 0 ? null : JsonSerializer.Deserialize<BaseResult<T>>(text, Json);

        return new ApiResponse<T>(response.StatusCode, body);
    }

    // 10.0.0.2, 10.0.0.3, ... (yerel ağlara ayrılmış adresler)
    private static string NextAddress()
    {
        int number = Interlocked.Increment(ref lastAddress);
        return $"10.0.{number / 250}.{number % 250 + 1}";
    }
}