namespace GarminPersonalApi.Garmin;

public enum GarminFailure
{
    Timeout,
    RateLimited,
    Authentication,
    Upstream
}

public sealed class GarminApiException(GarminFailure failure, string message, Exception? innerException = null)
    : Exception(message, innerException)
{
    public GarminFailure Failure { get; } = failure;
}
