using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using NUnit.Framework;
using Verisoft.Core.Keycloak.Extensions;

namespace Verisoft.Core.Keycloak.Test;

public class StaticSigningKeysTests
{
    private const string Issuer = "https://issuer.example/realms/test";

    [TestCase("first", true)]
    [TestCase("second", true)]
    [TestCase("unknown", false)]
    [TestCase("signature", false)]
    [TestCase("issuer", false)]
    [TestCase("audience", false)]
    [TestCase("expired", false)]
    [TestCase("subject", false)]
    [TestCase("unsigned", false)]
    [TestCase("algorithm", false)]
    public async Task OfflineBearerValidatesWithoutNetwork(string scenario, bool expected)
    {
        using var first = RSA.Create(2048);
        using var second = RSA.Create(2048);
        using var other = RSA.Create(2048);
        var values = Values(first);
        AddKey(values, second, 1, "second");
        var services = new ServiceCollection().AddLogging();
        services.AddVerisoftKeycloak(new ConfigurationBuilder().AddInMemoryCollection(values).Build());
        var network = new RejectNetwork();
        services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, o => o.Backchannel = new HttpClient(network));
        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>().Get(JwtBearerDefaults.AuthenticationScheme);
        Assert.That(options.ConfigurationManager, Is.TypeOf<StaticConfigurationManager<OpenIdConnectConfiguration>>());
        options.ConfigurationManager!.RequestRefresh();
        var signingKey = new RsaSecurityKey(scenario == "second" ? second : scenario == "signature" ? other : first)
        {
            KeyId = scenario == "unknown" ? "unknown" : scenario == "second" ? "second" : "first",
        };
        var token = new JwtSecurityToken(scenario == "issuer" ? "https://wrong.example" : Issuer,
            scenario == "audience" ? "wrong" : "demo-api",
            scenario == "subject" ? Array.Empty<Claim>() : new[] { new Claim("sub", "subject") },
            DateTime.UtcNow.AddMinutes(-10), scenario == "expired" ? DateTime.UtcNow.AddMinutes(-5) : DateTime.UtcNow.AddMinutes(5),
            scenario == "unsigned" ? null : new SigningCredentials(signingKey,
                scenario == "algorithm" ? SecurityAlgorithms.RsaSha512 : SecurityAlgorithms.RsaSha256));
        for (var attempt = 0; attempt < 2; attempt++)
        {
            using var scope = provider.CreateScope();
            var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
            context.Request.Headers.Authorization = "Bearer " + new JwtSecurityTokenHandler().WriteToken(token);
            var result = await context.AuthenticateAsync(JwtBearerDefaults.AuthenticationScheme);
            Assert.That(result.Succeeded, Is.EqualTo(expected), result.Failure?.ToString());
        }
        Assert.That(network.Calls, Is.Zero);
    }

    [TestCase("[]")]
    [TestCase("{}")]
    [TestCase("null")]
    public void EmptySigningKeysInJsonCannotEnableDiscovery(string value)
    {
        var json = $$$"""
            {"Keycloak":{"Authority":"{{{Issuer}}}","Audience":"demo-api","SigningKeys":{{{value}}}}}
            """;
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(json));
        var configuration = new ConfigurationBuilder().AddJsonStream(stream).Build();
        var error = Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddVerisoftKeycloak(configuration));
        Assert.That(error!.Message, Does.Contain("Keycloak:SigningKeys"));
    }

    [TestCase("empty")]
    [TestCase("duplicate")]
    [TestCase("private")]
    [TestCase("unknown")]
    [TestCase("kty")]
    [TestCase("alg")]
    [TestCase("use")]
    [TestCase("kid")]
    [TestCase("n")]
    [TestCase("e")]
    public void InvalidConfigurationFailsAtRegistration(string scenario)
    {
        using var rsa = RSA.Create(2048);
        var values = Values(rsa);
        switch (scenario)
        {
            case "empty":
                values = values.Where(p => !p.Key.StartsWith("Keycloak:SigningKeys:")).ToDictionary(p => p.Key, p => p.Value);
                values["Keycloak:SigningKeys"] = "";
                break;
            case "kid": values["Keycloak:SigningKeys:0:kid"] = " "; break;
            case "duplicate": AddKey(values, rsa, 1, "first"); break;
            case "private": values["Keycloak:SigningKeys:0:d"] = "forbidden"; break;
            case "unknown": values["Keycloak:SigningKeys:0:unexpected"] = "value"; break;
            default: values["Keycloak:SigningKeys:0:" + scenario] = "invalid!"; break;
        }
        Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddVerisoftKeycloak(
            new ConfigurationBuilder().AddInMemoryCollection(values).Build()));
    }

    [Test]
    public void DiscoveryRemainsDefault()
    {
        var values = new Dictionary<string, string?> { ["Keycloak:Authority"] = Issuer, ["Keycloak:Audience"] = "demo-api" };
        var services = new ServiceCollection().AddLogging();
        services.AddVerisoftKeycloak(new ConfigurationBuilder().AddInMemoryCollection(values).Build());
        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>().Get(JwtBearerDefaults.AuthenticationScheme);
        Assert.That(options.ConfigurationManager, Is.TypeOf<ConfigurationManager<OpenIdConnectConfiguration>>());
        Assert.That(options.RefreshOnIssuerKeyNotFound, Is.True);
    }

    private static Dictionary<string, string?> Values(RSA rsa)
    {
        var values = new Dictionary<string, string?> { ["Keycloak:Authority"] = Issuer, ["Keycloak:Audience"] = "demo-api" };
        AddKey(values, rsa, 0, "first");
        return values;
    }

    private static void AddKey(Dictionary<string, string?> values, RSA rsa, int index, string kid)
    {
        var key = rsa.ExportParameters(false);
        var prefix = $"Keycloak:SigningKeys:{index}:";
        values[prefix + "kid"] = kid;
        values[prefix + "kty"] = "RSA";
        values[prefix + "n"] = Base64UrlEncoder.Encode(key.Modulus);
        values[prefix + "e"] = Base64UrlEncoder.Encode(key.Exponent);
    }

    private sealed class RejectNetwork : HttpMessageHandler
    {
        public int Calls { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            throw new InvalidOperationException("Offline authentication must never access the network.");
        }
    }
}
