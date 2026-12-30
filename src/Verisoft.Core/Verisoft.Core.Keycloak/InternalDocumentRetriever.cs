using Microsoft.IdentityModel.Protocols;

namespace Verisoft.Core.Keycloak;

// Discovery advertises the public issuer; containers must fetch its JWKS internally.
internal sealed class InternalDocumentRetriever(string authority, string metadataAddress, IDocumentRetriever inner) : IDocumentRetriever
{
    private readonly string publicPrefix = authority.TrimEnd('/') + "/";
    private readonly string internalPrefix = metadataAddress[..metadataAddress.IndexOf("/.well-known/", StringComparison.Ordinal)].TrimEnd('/') + "/";

    public Task<string> GetDocumentAsync(string address, CancellationToken cancel)
    {
        if (address.StartsWith(publicPrefix, StringComparison.Ordinal))
        {
            address = internalPrefix + address[publicPrefix.Length..];
        }

        return inner.GetDocumentAsync(address, cancel);
    }
}
