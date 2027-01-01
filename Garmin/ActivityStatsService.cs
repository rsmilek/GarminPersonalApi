using GarminPersonalApi.Models;

namespace GarminPersonalApi.Garmin;

/// <summary>
/// Aggregates Garmin data over long periods (up to 5 years) by splitting requests into windows and pages.
/// </summary>
public sealed class ActivityStatsService(
    IGarminClient garminClient,
    ILogger<ActivityStatsService> logger)
{
    // Garmin limits the daily steps range per request; 28 days is the assumed safe window.
    internal const int StepsWindowDays = 28;
    internal const int ActivityPageSize = 100;
    internal const int MaxRangeYears = 5;
    internal const int MaxRangeDays = MaxRangeYears * 366;
    private const int MaxActivityPages = 100;

    public async Task<StepsSummary> GetStepsSummaryAsync(DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken)
    {
        ValidateRange(startDate, endDate);
        logger.LogInformation("Calculating steps summary from {StartDate} through {EndDate}.", startDate, endDate);

        long totalSteps = 0;
        long totalDistanceMeters = 0;
        var days = new HashSet<DateOnly>();

        for (var windowStart = startDate; windowStart <= endDate; windowStart = windowStart.AddDays(StepsWindowDays))
        {
            var windowEnd = DateOnly.FromDayNumber(Math.Min(windowStart.DayNumber + StepsWindowDays - 1, endDate.DayNumber));
            logger.LogInformation("Fetching daily steps from {WindowStart} through {WindowEnd}.", windowStart, windowEnd);
            var items = await garminClient.GetDailyStepsAsync(windowStart, windowEnd, cancellationToken);
            logger.LogInformation("Received {DayCount} daily step records for this window.", items.Count);

            foreach (var item in items)
            {
                if (!days.Add(item.CalendarDate))
                    continue;

                totalSteps += item.TotalSteps;
                totalDistanceMeters += item.TotalDistance;
            }
        }

        var dayCount = endDate.DayNumber - startDate.DayNumber + 1;
        logger.LogInformation("Steps summary includes {DailyRecordCount} unique daily records and {TotalSteps} steps.", days.Count, totalSteps);
        return new StepsSummary(
            startDate,
            endDate,
            dayCount,
            totalSteps,
            Math.Round((double)totalSteps / dayCount, 1),
            ToKm(totalDistanceMeters));
    }

    public async Task<DistanceSummary> GetDistanceSummaryAsync(IReadOnlyCollection<string> activityTypes, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken)
    {
        ValidateRange(startDate, endDate);

        var types = activityTypes
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (types.Count == 0)
            throw new ArgumentException("At least one activity type is required.", nameof(activityTypes));

        logger.LogInformation("Calculating distance summary for {ActivityTypes} from {StartDate} through {EndDate}.", string.Join(", ", types), startDate, endDate);

        double totalDistanceMeters = 0;
        double totalDurationSeconds = 0;
        // A parent type may already include its subtypes, so de-duplicate across types.
        var seen = new HashSet<long>();
        var count = 0;

        foreach (var type in types)
        {
            for (var page = 0; page < MaxActivityPages; page++)
            {
                logger.LogInformation("Fetching activity page {PageNumber} for type {ActivityType}.", page + 1, type);
                var items = await garminClient.GetActivityPageAsync(type, startDate, endDate, page * ActivityPageSize, ActivityPageSize, cancellationToken);
                logger.LogInformation("Received {ActivityCount} activities on page {PageNumber} for type {ActivityType}.", items.Count, page + 1, type);

                foreach (var activity in items)
                {
                    if (activity.ActivityId is { } id && !seen.Add(id))
                        continue;

                    count++;
                    totalDistanceMeters += activity.Distance ?? 0;
                    totalDurationSeconds += activity.Duration ?? 0;
                }

                if (items.Count < ActivityPageSize)
                    break;
            }
        }

        logger.LogInformation("Distance summary includes {ActivityCount} activities across {ActivityTypeCount} types.", count, types.Count);
        return new DistanceSummary(
            types,
            startDate,
            endDate,
            count,
            ToKm(totalDistanceMeters),
            Math.Round(totalDurationSeconds / 3600, 2));
    }

    private static void ValidateRange(DateOnly startDate, DateOnly endDate)
    {
        if (startDate > endDate)
            throw new ArgumentException("startDate must not be after endDate.");
        if (endDate.DayNumber - startDate.DayNumber + 1 > MaxRangeDays)
            throw new ArgumentException($"Date range must not exceed {MaxRangeDays} days.");
    }

    private static double ToKm(double meters) => Math.Round(meters / 1000, 2);
}
