using System.Net;
using System.Text;
using Newtonsoft.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Verisoft.DemoApi.Client;

var configuration = new ConfigurationBuilder().AddEnvironmentVariables().AddCommandLine(args).Build();
var services = new ServiceCollection();
services.AddSingleton<IConfiguration>(configuration);
services.AddLogging(builder => builder.AddSimpleConsole().AddFilter("System.Net.Http.HttpClient", LogLevel.None));
services.AddHttpClient("demo-api", client =>
{
    client.BaseAddress = new Uri(configuration["Keycloak:ServiceAccounts:DemoApi:ApiBaseUrl"]
        ?? throw new InvalidOperationException("ApiBaseUrl is required."));
}).AddHttpMessageHandler(() => new V1ListRouteHandler())
  .AddKeycloakServiceAccount("DemoApi");
using var provider = services.BuildServiceProvider();
var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger("DemoWorker");
var api = new ClientClient(new FactorySettings(provider.GetRequiredService<IHttpClientFactory>()));
using var cancellation = new CancellationTokenSource(TimeSpan.FromMinutes(2));
var token = cancellation.Token;
try
{
    var matches = await api.ListAsync(0, 100, new[] { "Service account disposable demo" },
        null, null, null, null, null, null, null, null, null, null, token);
    var candidates = matches.Data.Where(record => record.Name == "Service account disposable demo").ToArray();
    if (candidates.Length != 1 || matches.Total > 100)
    {
        throw new InvalidOperationException("Exactly one disposable record is required.");
    }

    var id = candidates[0].Id;
    using var http = provider.GetRequiredService<IHttpClientFactory>().CreateClient("demo-api");
    using var read = await http.GetAsync($"v1/Client/{id}", token);
    logger.LogInformation("Read status {Status}", (int)read.StatusCode);
    if (!read.IsSuccessStatusCode) return 1;
    var record = JsonConvert.DeserializeObject<Verisoft.DemoApi.Client.Client>(await read.Content.ReadAsStringAsync(token))
        ?? throw new InvalidOperationException("Missing record.");
    if (record.Name != "Service account disposable demo"
        || record.AccountingSystemClientId != "demo-import-service-disposable")
    {
        throw new InvalidOperationException("Disposable record marker does not match.");
    }

    var edit = new ClientEditModel
    {
        Name = record.Name,
        TradeId = record.TradeId,
        VatId = record.VatId,
        Representative = record.Representative,
        TradeRegisterEntry = record.TradeRegisterEntry,
        NumberOfEmployees = record.NumberOfEmployees,
        Description = record.Description,
        ContactNote = "Updated by service account demo",
        AccountingSystemClientId = record.AccountingSystemClientId,
        WebsiteUrl = record.WebsiteUrl,
        RecruitmentUrl = record.RecruitmentUrl,
        CompanyActivity = record.CompanyActivity,
        TaxDomicile = record.TaxDomicile,
        ParentClientId = record.ParentClientId,
    };
    // V1 exposes the explicit permission policies; the generated proxy targets V2.
    using var content = new StringContent(JsonConvert.SerializeObject(edit), Encoding.UTF8, "application/json");
    using var update = await http.PutAsync($"v1/Client/{id}", content, token);
    logger.LogInformation("Update status {Status}", (int)update.StatusCode);
    if (!update.IsSuccessStatusCode) return 1;
    using var delete = await http.DeleteAsync($"v1/Client/{int.MaxValue}", token);
    logger.LogInformation("Delete status {Status}", (int)delete.StatusCode);
    if (delete.StatusCode != HttpStatusCode.Forbidden) return 1;

    return 0;
}
catch (ApiException exception)
{
    logger.LogError("API status {Status}", exception.StatusCode);
    return 1;
}
catch (Exception)
{
    // Exception messages can contain response bodies, assertions or configuration values.
    logger.LogError("Worker status failed");
    return 1;
}

internal sealed class FactorySettings(IHttpClientFactory factory) : IHttpClientFactorySettings
{
    public string ServiceUrl => string.Empty;

    public string AuthorizationToken => string.Empty;

    public HttpClient CreateHttpClient() => factory.CreateClient("demo-api");
}

// Keep the generated list query and response contract, but use the permission-protected V1 route.
internal sealed class V1ListRouteHandler : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Method == HttpMethod.Get && request.RequestUri is { } uri
            && uri.AbsolutePath.EndsWith("/v2/Client/list", StringComparison.Ordinal))
        {
            request.RequestUri = new Uri(uri, "../../v1/Client" + uri.Query);
        }

        return base.SendAsync(request, cancellationToken);
    }
}
