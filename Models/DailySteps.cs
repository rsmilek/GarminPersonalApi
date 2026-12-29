namespace GarminPersonalApi.Models;

public sealed record DailySteps(
    DateOnly CalendarDate, 
    int TotalSteps, 
    int TotalDistance, 
    int StepGoal
    );
