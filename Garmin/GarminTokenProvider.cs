using System.Net.Http.Headers;
using Microsoft.Extensions.Options;

namespace GarminPersonalApi.Garmin;

/// <summary>
/// Provides Garmin access tokens, caching them and refreshing as needed.
/// This provider will cache the access token and refresh it when it is expired or rejected.
/// </summary>
public sealed class GarminTokenProvider(
    IHttpClientFactory httpClientFactory,
    IOptions<GarminOptions> options,
    ILogger<GarminTokenProvider> logger,
    ILogger<GarminClient> clientLogger)
{
    public const string HttpClientName = "GarminToken";

    private const string TokenUri = "/personalapitoken-service/personal-api/personal-api-key/token";
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromHours(23);

    private readonly SemaphoreSlim _tokenGate = new(1, 1);
    private volatile TokenEntry? _token;

    private sealed record TokenEntry(string Value, DateTimeOffset ExpiresAt);

    public async Task<string> GetTokenAsync(string? rejectedToken, CancellationToken cancellationToken)
    {
        // This is double-checked locking. The first check is a fast path that returns the cached token without taking the lock.
        // If the cache misses, the code waits on _tokenGate. Another request may have refreshed the token while this one was waiting,
        // so the second check, inside the lock, avoids a duplicate call to Garmin's token endpoint.

        if (TryGetCachedToken(rejectedToken, out var token))
            return token;

        await _tokenGate.WaitAsync(cancellationToken);
        try
        {
            if (TryGetCachedToken(rejectedToken, out token))
                return token;

            token = await RequestTokenAsync(cancellationToken);
            _token = new TokenEntry(token, DateTimeOffset.UtcNow + TokenLifetime);
            return token;
        }
        finally
        {
            _tokenGate.Release();
        }
    }

    private bool TryGetCachedToken(string? rejectedToken, out string token)
    {
        var entry = _token;
        if (entry is not null && entry.ExpiresAt > DateTimeOffset.UtcNow && entry.Value != rejectedToken)
        {
            token = entry.Value;
            return true;
        }

        token = string.Empty;
        return false;
    }

    private async Task<string> RequestTokenAsync(CancellationToken cancellationToken)
    {
        var client = new GarminClient(clientLogger, httpClientFactory.CreateClient(HttpClientName));

        using var request = new HttpRequestMessage(HttpMethod.Post, TokenUri);
        request.Headers.Authorization = new AuthenticationHeaderValue("ApiKey", options.Value.ApiKey);

        using var response = await client.SendAsync(request, "token", cancellationToken);
        client.EnsureSuccess(response, "token");

        var token = (await response.Content.ReadAsStringAsync(cancellationToken)).Trim();
        if (token.Length == 0)
            throw new GarminApiException(GarminFailure.Upstream, "Garmin returned an empty access token.");

        logger.LogInformation("Obtained a new Garmin access token.");
        return token;
    }
}
