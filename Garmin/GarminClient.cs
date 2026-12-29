using System.Net;

namespace GarminPersonalApi.Garmin;

/// <summary>
/// Garmin Connect Personal API client for sending requests and handling responses.
/// </summary>
public sealed class GarminClient(
    ILogger<GarminClient> logger, 
    HttpClient httpClient)
{
    public async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, string operation, CancellationToken cancellationToken)
    {
        using (request)
        {
            try
            {
                var response = await httpClient.SendAsync(request, cancellationToken);
                if (response.StatusCode == HttpStatusCode.TooManyRequests)
                {
                    response.Dispose();
                    logger.LogWarning("Garmin {Operation} request was rate limited.", operation);
                    throw new GarminApiException(GarminFailure.RateLimited, "Garmin rate limit reached.");
                }

                return response;
            }
            catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning("Garmin {Operation} request timed out.", operation);
                throw new GarminApiException(GarminFailure.Timeout, $"Garmin {operation} request timed out.", ex);
            }
            catch (HttpRequestException ex)
            {
                logger.LogWarning("Garmin {Operation} request failed to connect.", operation);
                throw new GarminApiException(GarminFailure.Upstream, $"Garmin {operation} request failed.", ex);
            }
        }
    }

    public void EnsureSuccess(HttpResponseMessage response, string operation)
    {
        if (response.IsSuccessStatusCode)
            return;

        logger.LogWarning("Garmin {Operation} request failed with status {StatusCode}.", operation, (int)response.StatusCode);

        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            throw new GarminApiException(GarminFailure.Authentication, $"Garmin {operation} request was not authorized.");

        throw new GarminApiException(GarminFailure.Upstream, $"Garmin {operation} request failed with status {(int)response.StatusCode}.");
    }

}
