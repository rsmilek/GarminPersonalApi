using GarminPersonalApi.Models;

namespace GarminPersonalApi.Garmin;

public interface IGarminClient
{
    Task<IReadOnlyList<DailySteps>> GetDailyStepsAsync(DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken);

    Task<IReadOnlyList<ActivityType>> GetActivityTypesAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<Activity>> GetActivityListAsync(string activityType, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken);

    Task<IReadOnlyList<Activity>> GetActivityPageAsync(string activityType, DateOnly startDate, DateOnly endDate, int offset, int limit, CancellationToken cancellationToken);
}
