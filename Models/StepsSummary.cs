namespace GarminPersonalApi.Models;

public sealed record StepsSummary(
    DateOnly StartDate,
    DateOnly EndDate,
    int Days,
    long TotalSteps,
    double AverageStepsPerDay,
    double TotalDistanceKm
    );
