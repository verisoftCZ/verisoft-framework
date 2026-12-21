using System.IdentityModel.Tokens.Jwt;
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

public class AuthenticationTests
{
    private const string Issuer = "http://localhost:8080/realms/verisoft";

    [TestCase("valid", true)]
    [TestCase("issuer", false)]
    [TestCase("foreignDiscovery", false)]
    [TestCase("audience", false)]
    [TestCase("expired", false)]
    [TestCase("signature", false)]
    [TestCase("unsigned", false)]
    [TestCase("subject", false)]
    public async Task BearerValidatesTokens(string scenario, bool success)
    {
        using var rsa = RSA.Create(2048);
        using var otherRsa = RSA.Create(2048);
        var key = new RsaSecurityKey(rsa) { KeyId = "test" };
        var services = new ServiceCollection().AddLogging();
        services.AddVerisoftKeycloak(Configuration());
        services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
        {
            var discovery = new OpenIdConnectConfiguration { Issuer = scenario == "foreignDiscovery" ? "https://wrong.test" : Issuer };
            discovery.SigningKeys.Add(key);
            options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(discovery);
        });
        using var provider = services.BuildServiceProvider();
        var claims = new List<Claim>
        {
            new("preferred_username", "editor"), new("given_name", "Demo"),
            new("family_name", "Editor"), new("email", "editor@example.test"),
            new("realm_access", "{\"roles\":[\"Demo_Edit\"]}", JsonClaimValueTypes.Json),
        };
        if (scenario != "subject") claims.Add(new Claim("sub", "stable-id"));
        var signingKey = scenario == "signature" ? new RsaSecurityKey(otherRsa) { KeyId = "test" } : key;
        var token = new JwtSecurityToken(
            scenario is "issuer" or "foreignDiscovery" ? "https://wrong.test" : Issuer,
            scenario == "audience" ? "wrong" : "demo-api", claims,
            DateTime.UtcNow.AddMinutes(-10),
            scenario == "expired" ? DateTime.UtcNow.AddMinutes(-5) : DateTime.UtcNow.AddMinutes(5),
            scenario == "unsigned" ? null : new SigningCredentials(signingKey, SecurityAlgorithms.RsaSha256));
        var context = new DefaultHttpContext { RequestServices = provider };
        context.Request.Headers.Authorization = "Bearer " + new JwtSecurityTokenHandler().WriteToken(token);
        var result = await context.AuthenticateAsync(JwtBearerDefaults.AuthenticationScheme);
        Assert.That(result.Succeeded, Is.EqualTo(success), result.Failure?.ToString());
        if (success)
        {
            Assert.Multiple(() =>
            {
                Assert.That(result.Principal!.IsInRole("Demo_Edit"), Is.True);
                Assert.That(result.Principal.IsInRole("Admin"), Is.False);
                Assert.That(result.Principal.FindFirst(ClaimTypes.NameIdentifier)?.Value, Is.EqualTo("stable-id"));
                Assert.That(result.Principal.Identity!.Name, Is.EqualTo("editor"));
                Assert.That(result.Principal.FindFirst(ClaimTypes.GivenName)?.Value, Is.EqualTo("Demo"));
                Assert.That(result.Principal.FindFirst(ClaimTypes.Surname)?.Value, Is.EqualTo("Editor"));
                Assert.That(result.Principal.FindFirst(ClaimTypes.Email)?.Value, Is.EqualTo("editor@example.test"));
            });
        }
    }

    [TestCase("{}")]
    [TestCase("invalid")]
    [TestCase("{\"roles\":null}")]
    [TestCase("[]")]
    [TestCase("{\"roles\":[1,null]}")]
    public void MissingOrMalformedRolesGrantNoPrivileges(string realm)
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("realm_access", realm) }, "Bearer"));
        KeycloakClaims.Map(principal);
        Assert.That(principal.Claims.Any(c => c.Type == ClaimTypes.Role), Is.False);
    }

    [Test]
    public void MappingIsIdempotent()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim("sub", "id"), new Claim("realm_access", "{\"roles\":[\"Admin\",\"Admin\"]}"),
        }, "Bearer"));
        KeycloakClaims.Map(principal);
        KeycloakClaims.Map(principal);
        Assert.That(principal.FindAll(ClaimTypes.Role).Count(), Is.EqualTo(1));
        Assert.That(principal.FindAll(ClaimTypes.NameIdentifier).Count(), Is.EqualTo(1));
    }

    [Test]
    public void HttpRequiresExplicitOptIn()
    {
        Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddVerisoftKeycloak(Configuration(true)));
    }

    [TestCase(Issuer + "/protocol/openid-connect/certs", "http://keycloak:8080/realms/verisoft/protocol/openid-connect/certs")]
    [TestCase("http://localhost:8080/realms/other/certs", "http://localhost:8080/realms/other/certs")]
    public async Task DiscoveryRetrievesPublicRealmKeysThroughInternalAddress(string address, string expected)
    {
        var inner = new RecordingRetriever();
        var retriever = new InternalDocumentRetriever(Issuer,
            "http://keycloak:8080/realms/verisoft/.well-known/openid-configuration", inner);
        await retriever.GetDocumentAsync(address, CancellationToken.None);
        Assert.That(inner.Address, Is.EqualTo(expected));
    }

    private sealed class RecordingRetriever : IDocumentRetriever
    {
        public string? Address { get; private set; }

        public Task<string> GetDocumentAsync(string address, CancellationToken cancel)
        {
            Address = address;
            return Task.FromResult("{}");
        }
    }

    private static IConfiguration Configuration(bool https = false) => new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["Keycloak:Authority"] = Issuer,
        ["Keycloak:Audience"] = "demo-api",
        ["Keycloak:MetadataAddress"] = "http://keycloak:8080/realms/verisoft/.well-known/openid-configuration",
        ["Keycloak:RequireHttpsMetadata"] = https.ToString(),
    }).Build();
}
