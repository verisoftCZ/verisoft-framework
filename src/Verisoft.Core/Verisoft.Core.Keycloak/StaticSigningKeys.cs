using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Verisoft.Core.Keycloak;

internal static class StaticSigningKeys
{
    public static IReadOnlyList<SecurityKey>? Read(IConfigurationSection keycloak)
    {
        // JSON null and empty objects can be present even when Exists() returns false.
        var section = keycloak.GetChildren().FirstOrDefault(child =>
            string.Equals(child.Key, "SigningKeys", StringComparison.OrdinalIgnoreCase));
        if (section == null) return null;
        var keys = new List<SecurityKey>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var allowed = new HashSet<string>(StringComparer.Ordinal) { "kid", "kty", "n", "e", "alg", "use" };
        foreach (var entry in section.GetChildren())
        {
            if (entry.Value != null || entry.GetChildren().Any(field => !allowed.Contains(field.Key) || field.GetChildren().Any()) ||
                string.IsNullOrWhiteSpace(entry["kid"]) || !ids.Add(entry["kid"]!) || entry["kty"] != "RSA" ||
                (entry["alg"] != null && entry["alg"] != "RS256") || (entry["use"] != null && entry["use"] != "sig"))
                throw Invalid();
            try
            {
                var modulus = Decode(entry["n"]);
                var exponent = Decode(entry["e"]);
                using var rsa = RSA.Create();
                rsa.ImportParameters(new RSAParameters { Modulus = modulus, Exponent = exponent });
                if (rsa.KeySize < 2048) throw Invalid();
                keys.Add(new RsaSecurityKey(rsa.ExportParameters(false)) { KeyId = entry["kid"] });
            }
            catch (Exception exception) when (exception is CryptographicException or FormatException or ArgumentException)
            {
                throw new InvalidOperationException("Keycloak:SigningKeys must contain valid public RSA JWKs.", exception);
            }
        }
        if (section.Value != null || keys.Count == 0) throw Invalid();
        return keys;
    }

    private static byte[] Decode(string? value)
    {
        if (string.IsNullOrEmpty(value) || value.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-' && c != '_')) throw Invalid();
        var bytes = Base64UrlEncoder.DecodeBytes(value);
        if (bytes.Length == 0 || bytes[0] == 0 || Base64UrlEncoder.Encode(bytes) != value) throw Invalid();
        return bytes;
    }

    private static InvalidOperationException Invalid() => new("Keycloak:SigningKeys requires unique kid values and public RSA JWKs (2048 bits minimum, RS256, sig); empty, private and unknown fields are rejected.");
}
