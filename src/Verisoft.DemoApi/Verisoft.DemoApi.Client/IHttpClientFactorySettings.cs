namespace Verisoft.DemoApi.Client;

/// <summary>Supplies a configured client, including its authentication handlers.</summary>
public interface IHttpClientFactorySettings : IClientSettings
{
    /// <summary>Creates a client owned and disposed by the generated API client.</summary>
    HttpClient CreateHttpClient();
}
