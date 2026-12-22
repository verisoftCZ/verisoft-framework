using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;

namespace Verisoft.Core.Keycloak.Client
{
    public sealed class KeycloakServiceAccountOptions
    {
        public string ClientId { get; set; } = "";
        public string TokenEndpoint { get; set; } = "";
        public string AssertionAudience { get; set; } = "";
        public string PrivateKeyPath { get; set; } = "";
        public string KeyId { get; set; } = "";
        public string ApiBaseUrl { get; set; } = "";
        public bool RequireHttps { get; set; } = true;
        public int TokenRefreshBeforeExpiration { get; set; } = 30;

        internal Uri Validate()
        {
            if (string.IsNullOrWhiteSpace(ClientId) || string.IsNullOrWhiteSpace(AssertionAudience) ||
                string.IsNullOrWhiteSpace(KeyId) || TokenRefreshBeforeExpiration < 0)
                throw new InvalidOperationException("Invalid Keycloak service account configuration.");
            foreach (var value in new[] { TokenEndpoint, ApiBaseUrl })
            {
                if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
                    (uri.Scheme != "https" && (RequireHttps || uri.Scheme != "http")) ||
                    uri.UserInfo.Length != 0 || uri.Fragment.Length != 0 || uri.Query.Length != 0)
                    throw new InvalidOperationException("Service account endpoints must be absolute HTTP(S) URLs without credentials, queries or fragments.");
            }
            var api = new Uri(ApiBaseUrl);
            if (!api.AbsolutePath.EndsWith('/')) throw new InvalidOperationException("ApiBaseUrl must end with '/'.");
            return api;
        }
    }

    /// <summary>Replace this service to sign assertions using an external key custodian.</summary>
    public interface IKeycloakAssertionSigner
    {
        ValueTask<string> SignAsync(string accountName, KeycloakServiceAccountOptions options, DateTimeOffset now, CancellationToken cancellationToken);
    }

    public sealed class RsaFileKeycloakAssertionSigner : IKeycloakAssertionSigner
    {
        public async ValueTask<string> SignAsync(string accountName, KeycloakServiceAccountOptions options, DateTimeOffset now, CancellationToken cancellationToken)
        {
            var pem = await File.ReadAllTextAsync(options.PrivateKeyPath, cancellationToken);
            using var rsa = RSA.Create();
            rsa.ImportFromPem(pem);
            if (rsa.KeySize < 2048) throw new InvalidOperationException("RSA keys must be at least 2048 bits.");
            var key = new RsaSecurityKey(rsa)
            {
                KeyId = options.KeyId,
                // Cached signature providers would reuse this call's disposed RSA on refresh.
                CryptoProviderFactory = new CryptoProviderFactory { CacheSignatureProviders = false },
            };
            var jwt = new JwtSecurityToken(options.ClientId, options.AssertionAudience,
                new[] { new Claim("sub", options.ClientId), new Claim("jti", Guid.NewGuid().ToString("N")) },
                now.UtcDateTime, now.AddMinutes(1).UtcDateTime, new SigningCredentials(key, SecurityAlgorithms.RsaSha256));
            return new JwtSecurityTokenHandler().WriteToken(jwt);
        }
    }

    internal sealed class ServiceAccountTokens(IHttpClientFactory clients, IKeycloakAssertionSigner signer, TimeProvider clock)
    {
        private sealed class Entry
        {
            public readonly SemaphoreSlim Gate = new(1, 1);
            public string? Token;
            public DateTimeOffset RefreshAt;
        }
        private readonly ConcurrentDictionary<string, Entry> entries = new(StringComparer.Ordinal);
        internal async Task<string> GetAsync(string name, KeycloakServiceAccountOptions options, CancellationToken cancellationToken)
        {
            var entry = entries.GetOrAdd(name, _ => new Entry());
            await entry.Gate.WaitAsync(cancellationToken);
            try
            {
                if (entry.Token is not null && clock.GetUtcNow() < entry.RefreshAt) return entry.Token;
                var started = clock.GetUtcNow();
                var assertion = await signer.SignAsync(name, options, started, cancellationToken);
                using var request = new HttpRequestMessage(HttpMethod.Post, options.TokenEndpoint)
                {
                    Content = new FormUrlEncodedContent(new Dictionary<string, string>
                    {
                        ["grant_type"] = "client_credentials", ["client_id"] = options.ClientId,
                        ["client_assertion_type"] = "urn:ietf:params:oauth:client-assertion-type:jwt-bearer",
                        ["client_assertion"] = assertion,
                    }),
                };
                using var client = clients.CreateClient("Keycloak.ServiceAccount.Token");
                using var response = await client.SendAsync(request, cancellationToken);
                if (!response.IsSuccessStatusCode) throw new HttpRequestException("Keycloak token acquisition failed.", null, response.StatusCode);
                using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
                var root = json.RootElement;
                if (!root.TryGetProperty("access_token", out var token) || string.IsNullOrWhiteSpace(token.GetString()) ||
                    !root.TryGetProperty("token_type", out var type) || !string.Equals(type.GetString(), "Bearer", StringComparison.OrdinalIgnoreCase) ||
                    !root.TryGetProperty("expires_in", out var expires) || !expires.TryGetInt32(out var seconds) || seconds <= 0)
                    throw new HttpRequestException("Keycloak returned an invalid token response.");
                entry.Token = token.GetString()!;
                entry.RefreshAt = started.AddSeconds(seconds - Math.Min(options.TokenRefreshBeforeExpiration, seconds / 2.0));
                return entry.Token;
            }
            finally { entry.Gate.Release(); }
        }
    }

    internal sealed class ServiceAccountHandler(string name, KeycloakServiceAccountOptions options, ServiceAccountTokens tokens) : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var allowed = options.Validate();
            var target = request.RequestUri;
            if (target is null || !target.IsAbsoluteUri || target.Scheme != allowed.Scheme ||
                target.Host != allowed.Host || target.Port != allowed.Port || target.UserInfo.Length != 0 ||
                !target.AbsolutePath.StartsWith(allowed.AbsolutePath, StringComparison.Ordinal) ||
                target.AbsolutePath.Contains("%2f", StringComparison.OrdinalIgnoreCase) || target.AbsolutePath.Contains("%5c", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Request destination is outside the configured service account API.");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await tokens.GetAsync(name, options, cancellationToken));
            return await base.SendAsync(request, cancellationToken);
        }
    }
}

namespace Microsoft.Extensions.DependencyInjection
{
    using Verisoft.Core.Keycloak.Client;
    public static class KeycloakServiceAccountExtensions
    {
        public static IHttpClientBuilder AddKeycloakServiceAccount(this IHttpClientBuilder builder, string accountName)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(accountName);
            builder.Services.TryAddSingleton<TimeProvider>(TimeProvider.System);
            builder.Services.TryAddSingleton<IKeycloakAssertionSigner, RsaFileKeycloakAssertionSigner>();
            builder.Services.TryAddSingleton<ServiceAccountTokens>();
            builder.Services.AddHttpClient("Keycloak.ServiceAccount.Token").ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
            KeycloakServiceAccountOptions Read(IServiceProvider services)
            {
                var options = new KeycloakServiceAccountOptions();
                services.GetRequiredService<IConfiguration>().GetSection($"Keycloak:ServiceAccounts:{accountName}").Bind(options);
                options.Validate();
                return options;
            }
            builder.ConfigureHttpClient((services, client) => client.BaseAddress = new Uri(Read(services).ApiBaseUrl));
            builder.ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
            return builder.AddHttpMessageHandler(services => new ServiceAccountHandler(accountName, Read(services), services.GetRequiredService<ServiceAccountTokens>()));
        }
    }
}
