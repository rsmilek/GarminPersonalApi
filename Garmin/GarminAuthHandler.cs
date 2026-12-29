using System.Net;
using System.Net.Http.Headers;

namespace GarminPersonalApi.Garmin;

/// <summary>
/// HTTP message handler that attaches Garmin access tokens to requests and retries on authentication failure.
/// </summary>
/// <remarks>
/// This handler will attempt to resend the request with a new token if the initial request is rejected due to authentication failure.
/// Only bodyless requests are supported for retries.
/// </remarks>
public sealed class GarminAuthHandler(
    GarminTokenProvider tokenProvider, 
    ILogger<GarminAuthHandler> logger)
    : DelegatingHandler
{
    private const string BearerScheme = "Bearer";

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = await tokenProvider.GetTokenAsync(rejectedToken: null, cancellationToken);
        request.Headers.Authorization = new AuthenticationHeaderValue(BearerScheme, token);

        var response = await base.SendAsync(request, cancellationToken);
        if (response.StatusCode is not (HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden))
            return response;

        response.Dispose();
        logger.LogInformation("Garmin rejected the access token; requesting a new one.");
        token = await tokenProvider.GetTokenAsync(rejectedToken: token, cancellationToken);

        // A request cannot be resent; only bodyless requests are supported.
        var retryRequest = new HttpRequestMessage(request.Method, request.RequestUri);
        foreach (var header in request.Headers)
            retryRequest.Headers.TryAddWithoutValidation(header.Key, header.Value);
        retryRequest.Headers.Authorization = new AuthenticationHeaderValue(BearerScheme, token);

        return await base.SendAsync(retryRequest, cancellationToken);
    }
}
