using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Verisoft.Core.Authentication;
using Verisoft.Core.Keycloak.Extensions;

namespace Verisoft.Core.Keycloak.Test;

public class ActorTests
{
    [TestCase(null, "web", true, false)]
    [TestCase(null, "demo-import-service", false, false)]
    [TestCase("service", "demo-import-service", false, true)]
    [TestCase("service", "unknown", false, false)]
    [TestCase("unknown", "demo-import-service", false, false)]
    public async Task PoliciesAndAuditDistinguishActors(string? marker, string client, bool user, bool service)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Keycloak:ServiceAccountClientIds:0"] = "demo-import-service",
        }).Build();
        var services = new ServiceCollection().AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddKeycloakActors(configuration);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var identity = new ClaimsIdentity(new[]
        {
            new Claim("sub", "subject"), new Claim("azp", client),
            new Claim("preferred_username", "Human"), new Claim("email", "human@example.test"),
        }, "Bearer", ClaimTypes.Name, ClaimTypes.Role);
        if (marker != null)
        {
            identity.AddClaim(new Claim("actor_type", marker));
        }

        var principal = new ClaimsPrincipal(identity);
        KeycloakClaims.Map(principal, new[] { "demo-import-service" });
        KeycloakClaims.Map(principal, new[] { "demo-import-service" });
        provider.GetRequiredService<IHttpContextAccessor>().HttpContext = new DefaultHttpContext { User = principal };
        var options = provider.GetRequiredService<Microsoft.Extensions.Options.IOptionsMonitor<Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerOptions>>().Get("Bearer");
        var validation = new Microsoft.AspNetCore.Authentication.JwtBearer.TokenValidatedContext(
            new DefaultHttpContext(),
            new Microsoft.AspNetCore.Authentication.AuthenticationScheme("Bearer", null, typeof(Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerHandler)), options)
        {
            Principal = principal,
        };
        await options.Events.OnTokenValidated(validation);
        Assert.That(validation.Result?.Failure != null, Is.EqualTo(!user && !service));
        var actor = scope.ServiceProvider.GetRequiredService<ICurrentActor>();
        var authorization = scope.ServiceProvider.GetRequiredService<IAuthorizationService>();
        Assert.Multiple(() =>
        {
            Assert.That(actor.IsUser, Is.EqualTo(user));
            Assert.That(actor.IsServiceAccount, Is.EqualTo(service));
            Assert.That(actor.AuditName, Is.EqualTo(service ? "service:demo-import-service" : user ? "Human" : "Unknown"));
            if (service)
            {
                Assert.That(principal.Identity!.Name, Is.EqualTo("service:demo-import-service"));
                Assert.That(identity.FindAll(ClaimTypes.Name).Count(), Is.EqualTo(1));
            }
        });
        Assert.That((await authorization.AuthorizeAsync(principal, null, "UserOnly")).Succeeded, Is.EqualTo(user));
        Assert.That((await authorization.AuthorizeAsync(principal, null, "ServiceAccountOnly")).Succeeded, Is.EqualTo(service));
        provider.GetRequiredService<IHttpContextAccessor>().HttpContext = new DefaultHttpContext();
        Assert.That(actor.IsAuthenticated, Is.False);
        Assert.That((await authorization.AuthorizeAsync(new ClaimsPrincipal(), null, "UserOnly")).Succeeded, Is.False);
        Assert.That((await authorization.AuthorizeAsync(new ClaimsPrincipal(), null, "ServiceAccountOnly")).Succeeded, Is.False);
    }
}
