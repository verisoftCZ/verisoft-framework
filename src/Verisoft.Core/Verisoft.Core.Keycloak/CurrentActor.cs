using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Verisoft.Core.Authentication;

namespace Verisoft.Core.Keycloak;

public sealed class CurrentActor(IHttpContextAccessor accessor, IConfiguration configuration) : ICurrentActor
{
    private ClaimsPrincipal Principal => accessor.HttpContext?.User ?? new ClaimsPrincipal();
    public bool IsAuthenticated => Principal.Identity?.IsAuthenticated == true;
    public bool IsServiceAccount => IsService(Principal, configuration.GetSection("Keycloak:ServiceAccountClientIds").Get<string[]>() ?? []);
    public bool IsUser => IsHuman(Principal, configuration.GetSection("Keycloak:ServiceAccountClientIds").Get<string[]>() ?? []);
    public string? SubjectId => IsAuthenticated ? Principal.FindFirst("sub")?.Value : null;
    public string? ClientId => IsServiceAccount ? Principal.FindFirst("azp")?.Value : null;
    public string AuditName => IsServiceAccount ? $"service:{ClientId}" : IsUser ? Principal.Identity?.Name ?? SubjectId ?? "Unknown" : "Unknown";

    internal static bool IsHuman(ClaimsPrincipal principal, IEnumerable<string> allowedClients) =>
        principal.Identity?.IsAuthenticated == true &&
        !principal.HasClaim(c => c.Type == "actor_type") &&
        !principal.FindAll("azp").Any(c => allowedClients.Contains(c.Value, StringComparer.Ordinal));

    internal static bool IsService(ClaimsPrincipal principal, IEnumerable<string> allowedClients)
    {
        var markers = principal.FindAll("actor_type").ToArray();
        var clients = principal.FindAll("azp").ToArray();
        return principal.Identity?.IsAuthenticated == true &&
            !string.IsNullOrWhiteSpace(principal.FindFirst("sub")?.Value) &&
            markers.Length == 1 && markers[0].Value == "service" &&
            clients.Length == 1 && allowedClients.Contains(clients[0].Value, StringComparer.Ordinal);
    }
}
