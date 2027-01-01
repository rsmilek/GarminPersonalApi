using System.Text.Json;
using GarminPersonalApi.Extensions;
using GarminPersonalApi.Models;

namespace GarminPersonalApi.Garmin;

/// <summary>
/// Garmin Connect Personal API service for sending requests and handling responses.
/// <see cref="https://developer.garmin.com/gc-developer-program/personal/personal-faq/" /> for more information.
/// </summary>
public sealed class GarminApiService(GarminClient garminClient) : IGarminClient
{
    public Task<IReadOnlyList<DailySteps>> GetDailyStepsAsync(DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken)
    {
        var url = $"/usersummary-service/stats/steps/daily/{startDate.ToIsoString()}/{endDate.ToIsoString()}";
        return GetJsonListAsync<DailySteps>(url, "daily steps", cancellationToken);
    }

    public Task<IReadOnlyList<ActivityType>> GetActivityTypesAsync(CancellationToken cancellationToken)
    {
        var url = "/activity-service/activity/activityTypes/simple";
        return GetJsonListAsync<ActivityType>(url, "activity types", cancellationToken);
    }

    public Task<IReadOnlyList<Activity>> GetActivityListAsync(string activityType, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken)
    {
        var url = $"/activitylist-service/activities/search/activities?activityType={Uri.EscapeDataString(activityType)}&startDate={startDate.ToIsoString()}&endDate={endDate.ToIsoString()}";
        return GetJsonListAsync<Activity>(url, "ActivityList", cancellationToken);
    }

    public Task<IReadOnlyList<Activity>> GetActivityPageAsync(string activityType, DateOnly startDate, DateOnly endDate, int offset, int limit, CancellationToken cancellationToken)
    {
        var url = $"/activitylist-service/activities/search/activities?activityType={Uri.EscapeDataString(activityType)}&startDate={startDate.ToIsoString()}&endDate={endDate.ToIsoString()}&start={offset}&limit={limit}";
        return GetJsonListAsync<Activity>(url, "ActivityPage", cancellationToken);
    }

    private async Task<IReadOnlyList<T>> GetJsonListAsync<T>(string url, string operation, CancellationToken cancellationToken)
    {
        using var response = await garminClient.SendAsync(new HttpRequestMessage(HttpMethod.Get, url), operation, cancellationToken);
        garminClient.EnsureSuccess(response, operation);

        try
        {
            var items = await response.Content.ReadFromJsonAsync<T[]>(cancellationToken: cancellationToken);
            return items ?? [];
        }
        catch (JsonException ex)
        {
            throw new GarminApiException(GarminFailure.Upstream, $"Garmin returned an unexpected {operation} response.", ex);
        }
    }
}
