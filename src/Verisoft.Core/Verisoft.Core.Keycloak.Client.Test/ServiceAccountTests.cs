using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Verisoft.Core.Keycloak.Client;

namespace Verisoft.Core.Keycloak.Client.Test;

public class ServiceAccountTests
{
    [Test]
    public async Task FileSignerProducesFreshOneMinuteRs256Assertions()
    {
        using var rsa = RSA.Create(2048);
        var now = new Clock().Now;
        var options = new KeycloakServiceAccountOptions
        {
            ClientId = "demo-import-service",
            AssertionAudience = "https://identity.test/realms/verisoft",
            KeyId = "demo-import-key",
            PrivateKeyPath = Path.GetTempFileName(),
        };
        try
        {
            await File.WriteAllTextAsync(options.PrivateKeyPath, rsa.ExportPkcs8PrivateKeyPem());
            var signer = new RsaFileKeycloakAssertionSigner();
            var ids = new HashSet<string>();
            for (var i = 0; i < 2; i++)
            {
                var assertion = await signer.SignAsync("DemoApi", options, now, CancellationToken.None);
                var jwt = new JwtSecurityTokenHandler().ReadJwtToken(assertion);
                Assert.That(jwt.Header.Alg, Is.EqualTo("RS256"));
                Assert.That(jwt.Header.Kid, Is.EqualTo(options.KeyId));
                Assert.That(jwt.Issuer, Is.EqualTo(options.ClientId));
                Assert.That(jwt.Subject, Is.EqualTo(options.ClientId));
                Assert.That(jwt.Audiences, Is.EqualTo(new[] { options.AssertionAudience }));
                Assert.That(jwt.ValidFrom, Is.EqualTo(now.UtcDateTime));
                Assert.That(jwt.ValidTo, Is.EqualTo(now.AddMinutes(1).UtcDateTime));
                Assert.That(jwt.Id, Is.Not.Empty);
                Assert.That(ids.Add(jwt.Id), Is.True);
                var signed = Encoding.ASCII.GetBytes(jwt.RawHeader + "." + jwt.RawPayload);
                Assert.That(rsa.VerifyData(signed, Base64UrlEncoder.DecodeBytes(jwt.RawSignature),
                    HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1), Is.True);
            }
        }
        finally
        {
            File.Delete(options.PrivateKeyPath);
        }
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }
    private sealed class Signer : IKeycloakAssertionSigner
    {
        public ValueTask<string> SignAsync(string name, KeycloakServiceAccountOptions options, DateTimeOffset now, CancellationToken cancellationToken) => ValueTask.FromResult("assertion-" + name);
    }
    private sealed class Transport(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request);
    }
    private static HttpResponseMessage Token(string token) => new(HttpStatusCode.OK) { Content = new StringContent("{\"access_token\":\"" + token + "\",\"token_type\":\"Bearer\",\"expires_in\":100}") };
    private static ServiceProvider Setup(Clock clock, Func<HttpRequestMessage, Task<HttpResponseMessage>> token)
    {
        var services = new ServiceCollection();
        var config = new Dictionary<string, string?>();
        foreach (var name in new[] { "A", "B" })
        {
            var prefix = "Keycloak:ServiceAccounts:" + name + ":";
            foreach (var pair in new Dictionary<string, string> { ["ClientId"] = name, ["KeyId"] = "key", ["TokenEndpoint"] = "https://identity.test/token", ["AssertionAudience"] = "https://identity.test/realm", ["ApiBaseUrl"] = "https://api.test/api/", ["TokenRefreshBeforeExpiration"] = "10" }) config[prefix + pair.Key] = pair.Value;
        }
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(config).Build());
        services.AddSingleton<TimeProvider>(clock);
        services.AddSingleton<IKeycloakAssertionSigner, Signer>();
        foreach (var name in new[] { "A", "B" })
            services.AddHttpClient(name).AddKeycloakServiceAccount(name).ConfigurePrimaryHttpMessageHandler(() => new Transport(request => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(request.Headers.Authorization!.Parameter!) })));
        services.AddHttpClient("Keycloak.ServiceAccount.Token").ConfigurePrimaryHttpMessageHandler(() => new Transport(token));
        return services.BuildServiceProvider();
    }

    [Test]
    public async Task ConcurrentRequestsShareAcquisitionAndRefreshAtExpiry()
    {
        var clock = new Clock();
        var calls = 0;
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var services = Setup(clock, async _ => { var count = Interlocked.Increment(ref calls); entered.TrySetResult(); await release.Task; return Token("token" + count); });
        using var client = services.GetRequiredService<IHttpClientFactory>().CreateClient("A");
        var requests = Enumerable.Range(0, 20).Select(_ => client.GetStringAsync("clients")).ToArray();
        await entered.Task;
        Assert.That(calls, Is.EqualTo(1));
        release.SetResult();
        Assert.That(await Task.WhenAll(requests), Is.All.EqualTo("token1"));
        clock.Now = clock.Now.AddSeconds(89);
        Assert.That(await client.GetStringAsync("clients"), Is.EqualTo("token1"));
        clock.Now = clock.Now.AddSeconds(1);
        Assert.That(await client.GetStringAsync("clients"), Is.EqualTo("token2"));
        Assert.That(calls, Is.EqualTo(2));
    }

    [Test]
    public async Task FailedAcquisitionCanRetryAndAccountsAreIsolated()
    {
        var calls = 0;
        using var services = Setup(new Clock(), async request =>
        {
            if (Interlocked.Increment(ref calls) == 1) return new HttpResponseMessage(HttpStatusCode.BadRequest);
            var form = await request.Content!.ReadAsStringAsync();
            return Token(form.Contains("client_id=A") ? "accountA" : "accountB");
        });
        var factory = services.GetRequiredService<IHttpClientFactory>();
        using var a = factory.CreateClient("A");
        using var b = factory.CreateClient("B");
        Assert.ThrowsAsync<HttpRequestException>(async () => await a.GetStringAsync("clients"));
        Assert.That(await a.GetStringAsync("clients"), Is.EqualTo("accountA"));
        Assert.That(await b.GetStringAsync("clients"), Is.EqualTo("accountB"));
        Assert.That(await a.GetStringAsync("clients"), Is.EqualTo("accountA"));
        Assert.That(calls, Is.EqualTo(3));
    }

    [TestCase("https://evil.test/api/clients")]
    [TestCase("http://api.test/api/clients")]
    [TestCase("https://api.test/other")]
    [TestCase("https://api.test/api/../other")]
    public void DestinationRejectedBeforeTokenAcquisition(string target)
    {
        var calls = 0;
        using var services = Setup(new Clock(), _ => { calls++; return Task.FromResult(Token("secret")); });
        using var client = services.GetRequiredService<IHttpClientFactory>().CreateClient("A");
        Assert.ThrowsAsync<InvalidOperationException>(async () => await client.GetAsync(target));
        Assert.That(calls, Is.Zero);
    }
}
