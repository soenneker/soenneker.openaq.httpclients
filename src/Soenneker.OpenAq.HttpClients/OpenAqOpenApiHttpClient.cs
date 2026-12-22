using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Soenneker.Dtos.HttpClientOptions;
using Soenneker.Extensions.Configuration;
using Soenneker.OpenAq.HttpClients.Abstract;
using Soenneker.Utils.HttpClientCache.Abstract;

namespace Soenneker.OpenAq.HttpClients;

/// <inheritdoc cref="IOpenAqOpenApiHttpClient" />
public sealed class OpenAqOpenApiHttpClient : IOpenAqOpenApiHttpClient
{
    private readonly IHttpClientCache _httpClientCache;
    private readonly IConfiguration _config;
    private readonly string _clientId = CreateCacheKey();

    private static readonly Uri _prodBaseAddress = new("https://api.openaq.org/");

    public OpenAqOpenApiHttpClient(IHttpClientCache httpClientCache, IConfiguration config)
    {
        _httpClientCache = httpClientCache;
        _config = config;
    }

    public ValueTask<HttpClient> Get(CancellationToken cancellationToken = default)
    {
        return _httpClientCache.Get(_clientId, _config, static config =>
        {
            string? baseUrl = config["OpenAq:ClientBaseUrl"];
            var apiKey = config.GetStringStrict("OpenAq:ApiKey");
            string authHeaderName = config["OpenAq:AuthHeaderName"] ?? "X-API-Key";
            string? template = config["OpenAq:AuthHeaderValueTemplate"];
            string authHeaderValue = template is null ? apiKey : template.Replace("{token}", apiKey, StringComparison.Ordinal);

            return new HttpClientOptions
            {
                BaseAddress = baseUrl is null ? _prodBaseAddress : new Uri(baseUrl),
                DefaultRequestHeaders = new Dictionary<string, string>
                {
                    {authHeaderName, authHeaderValue},
                }
            };
        }, cancellationToken);
    }

    private static string CreateCacheKey()
    {
        Span<byte> bytes = stackalloc byte[16];
        Guid.NewGuid().TryWriteBytes(bytes);
        return System.Buffers.Text.Base64Url.EncodeToString(bytes);
    }

    public void Dispose()
    {
        _httpClientCache.RemoveSync(_clientId);
    }

    public ValueTask DisposeAsync()
    {
        return _httpClientCache.Remove(_clientId);
    }
}
