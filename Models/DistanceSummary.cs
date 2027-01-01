namespace GarminPersonalApi.Models;

public sealed record DistanceSummary(
    IReadOnlyList<string> ActivityTypes,
    DateOnly StartDate,
    DateOnly EndDate,
    int ActivityCount,
    double TotalDistanceKm,
    double TotalDurationHours
    );
