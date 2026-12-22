using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Verisoft.Core.Keycloak.Extensions;

public static class InstallExtension
{
    public static IServiceCollection AddVerisoftKeycloak(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection("Keycloak");
        var authority = Required("Authority").TrimEnd('/');
        var audience = Required("Audience");
        var metadata = section["MetadataAddress"] ?? authority + "/.well-known/openid-configuration";
        var requireHttps = section.GetValue("RequireHttpsMetadata", true);
        if (!Uri.TryCreate(authority, UriKind.Absolute, out var issuer) ||
            !Uri.TryCreate(metadata, UriKind.Absolute, out var discovery) ||
            (issuer.Scheme != "http" && issuer.Scheme != "https") ||
            (discovery.Scheme != "http" && discovery.Scheme != "https") ||
            !metadata.Contains("/.well-known/", StringComparison.Ordinal) ||
            (requireHttps && (issuer.Scheme != "https" || discovery.Scheme != "https")))
        {
            throw new InvalidOperationException("Keycloak requires valid HTTP(S) Authority and MetadataAddress; HTTP requires RequireHttpsMetadata=false.");
        }

        var signingKeys = StaticSigningKeys.Read(section);

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.Authority = authority;
            options.Audience = audience;
            options.MetadataAddress = metadata;
            options.RequireHttpsMetadata = requireHttps;
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = authority,
                IssuerValidator = (value, _, _) => string.Equals(value, authority, StringComparison.Ordinal)
                    ? value
                    : throw new SecurityTokenInvalidIssuerException("Issuer does not match Keycloak authority."),
                ValidateAudience = true,
                ValidAudience = audience,
                ValidateLifetime = true,
                RequireExpirationTime = true,
                RequireSignedTokens = true,
                ValidateIssuerSigningKey = true,
                NameClaimType = ClaimTypes.Name,
                RoleClaimType = ClaimTypes.Role,
                ClockSkew = TimeSpan.FromSeconds(30),
            };
            options.RefreshOnIssuerKeyNotFound = signingKeys == null;
            options.TokenValidationParameters.TryAllIssuerSigningKeys = signingKeys == null;
            if (signingKeys != null)
            {
                var staticConfiguration = new OpenIdConnectConfiguration { Issuer = authority };
                foreach (var key in signingKeys) staticConfiguration.SigningKeys.Add(key);
                options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(staticConfiguration);
                options.TokenValidationParameters.ValidAlgorithms = new[] { SecurityAlgorithms.RsaSha256 };
            }
            else options.ConfigurationManager = new ConfigurationManager<OpenIdConnectConfiguration>(
                metadata, new OpenIdConnectConfigurationRetriever(),
                new InternalDocumentRetriever(authority, metadata, new HttpDocumentRetriever { RequireHttps = requireHttps }));
            options.Events = new JwtBearerEvents
            {
                OnTokenValidated = context =>
                {
                    if (string.IsNullOrWhiteSpace(context.Principal?.FindFirst("sub")?.Value))
                    {
                        context.Fail("A subject identifier is required.");
                    }
                    else
                    {
                        KeycloakClaims.Map(context.Principal);
                    }

                    return Task.CompletedTask;
                },
            };
        });
        services.AddKeycloakActors(configuration);
        services.AddAuthorization();
        return services;

        string Required(string key) => !string.IsNullOrWhiteSpace(section[key])
            ? section[key]!
            : throw new InvalidOperationException($"Keycloak:{key} is required.");
    }
}
