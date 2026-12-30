using System.Security.Claims;
using System.Text.Json;

namespace Verisoft.Core.Keycloak;

public static class KeycloakClaims
{
    public static void Map(ClaimsPrincipal principal, IEnumerable<string>? serviceAccountClientIds = null)
    {
        foreach (var identity in principal.Identities.Where(i => i.IsAuthenticated))
        {
            if (CurrentActor.IsService(principal, serviceAccountClientIds ?? []))
            {
                foreach (var name in identity.FindAll(ClaimTypes.Name).ToArray())
                {
                    identity.RemoveClaim(name);
                }

                identity.AddClaim(new Claim(ClaimTypes.Name, $"service:{principal.FindFirst("azp")!.Value}"));
            }

            Copy("sub", ClaimTypes.NameIdentifier);
            Copy("preferred_username", ClaimTypes.Name);
            Copy("given_name", ClaimTypes.GivenName);
            Copy("family_name", ClaimTypes.Surname);
            Copy("email", ClaimTypes.Email);
            foreach (var claim in identity.FindAll("realm_access").ToArray())
            {
                try
                {
                    using var document = JsonDocument.Parse(claim.Value);
                    if (document.RootElement.ValueKind != JsonValueKind.Object ||
                        !document.RootElement.TryGetProperty("roles", out var roles) ||
                        roles.ValueKind != JsonValueKind.Array)
                    {
                        continue;
                    }

                    foreach (var role in roles.EnumerateArray())
                    {
                        if (role.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(role.GetString()) &&
                            !identity.HasClaim(ClaimTypes.Role, role.GetString()!))
                        {
                            identity.AddClaim(new Claim(ClaimTypes.Role, role.GetString()!));
                        }
                    }
                }
                catch (JsonException)
                {
                    // Invalid optional role data grants no roles.
                }
            }

            void Copy(string source, string destination)
            {
                var value = identity.FindFirst(source)?.Value;
                if (!string.IsNullOrWhiteSpace(value) && !identity.HasClaim(c => c.Type == destination))
                {
                    identity.AddClaim(new Claim(destination, value));
                }
            }
        }
    }
}
