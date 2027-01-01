using GarminPersonalApi.Extensions;
using GarminPersonalApi.Garmin;
using GarminPersonalApi.Models;
using Microsoft.AspNetCore.Mvc;

namespace GarminPersonalApi.Controllers;

[ApiController]
[Route("api")]
public class GarminController(IGarminClient garminClient) : ControllerBase
{
    [HttpGet("steps/daily")]
    [ProducesResponseType<IReadOnlyList<DailySteps>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<DailySteps>>> GetDailySteps(
        [FromQuery] string? startDate,
        [FromQuery] string? endDate,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();

        if (!startDate.TryParseIsoDate(out var start))
            errors[nameof(startDate)] = ["startDate must be a valid ISO date (yyyy-MM-dd)."];
        if (!endDate.TryParseIsoDate(out var end))
            errors[nameof(endDate)] = ["endDate must be a valid ISO date (yyyy-MM-dd)."];
        if (errors.Count == 0 && start > end)
            errors[nameof(startDate)] = ["startDate must not be after endDate."];

        if (errors.Count > 0)
            return ValidationProblem(new ValidationProblemDetails(errors));

        try
        {
            return Ok(await garminClient.GetDailyStepsAsync(start, end, cancellationToken));
        }
        catch (GarminApiException ex)
        {
            return ToProblem(ex);
        }
    }

    [HttpGet("activity/types")]
    [ProducesResponseType<IReadOnlyList<ActivityType>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ActivityType>>> GetActivityTypes(CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await garminClient.GetActivityTypesAsync(cancellationToken));
        }
        catch (GarminApiException ex)
        {
            return ToProblem(ex);
        }
    }

    [HttpGet("activityList")]
    [ProducesResponseType<IReadOnlyList<Activity>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<Activity>>> GetActivityList(
        [FromQuery] string? activityType,
        [FromQuery] string? startDate,
        [FromQuery] string? endDate,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(activityType))
            errors[nameof(activityType)] = ["activityType is required."];
        if (!startDate.TryParseIsoDate(out var start))
            errors[nameof(startDate)] = ["startDate must be a valid ISO date (yyyy-MM-dd)."];
        if (!endDate.TryParseIsoDate(out var end))
            errors[nameof(endDate)] = ["endDate must be a valid ISO date (yyyy-MM-dd)."];
        if (errors.Count == 0 && start > end)
            errors[nameof(startDate)] = ["startDate must not be after endDate."];

        if (errors.Count > 0)
            return ValidationProblem(new ValidationProblemDetails(errors));

        try
        {
            return Ok(await garminClient.GetActivityListAsync(activityType!, start, end, cancellationToken));
        }
        catch (GarminApiException ex)
        {
            return ToProblem(ex);
        }
    }

    [HttpGet("activityPage")]
    [ProducesResponseType<IReadOnlyList<Activity>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<Activity>>> GetActivityPage(
        [FromQuery] string? activityType,
        [FromQuery] string? startDate,
        [FromQuery] string? endDate,
        [FromQuery] int offset,
        [FromQuery] int limit,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(activityType))
            errors[nameof(activityType)] = ["activityType is required."];
        if (!startDate.TryParseIsoDate(out var start))
            errors[nameof(startDate)] = ["startDate must be a valid ISO date (yyyy-MM-dd)."];
        if (!endDate.TryParseIsoDate(out var end))
            errors[nameof(endDate)] = ["endDate must be a valid ISO date (yyyy-MM-dd)."];
        if (errors.Count == 0 && start > end)
            errors[nameof(startDate)] = ["startDate must not be after endDate."];
        if (offset < 0)
            errors[nameof(offset)] = ["offset must be non-negative."];
        if (limit < 1)
            errors[nameof(limit)] = ["limit must be at least 1."];

        if (errors.Count > 0)
            return ValidationProblem(new ValidationProblemDetails(errors));

        try
        {
            return Ok(await garminClient.GetActivityPageAsync(activityType!, start, end, offset, limit, cancellationToken));
        }
        catch (GarminApiException ex)
        {
            return ToProblem(ex);
        }
    }

    private ObjectResult ToProblem(GarminApiException ex) =>
        ex.Failure switch
        {
            GarminFailure.Timeout => Problem(statusCode: StatusCodes.Status504GatewayTimeout, title: "Garmin request timed out."),
            GarminFailure.RateLimited => Problem(statusCode: StatusCodes.Status429TooManyRequests, title: "Garmin rate limit reached."),
            _ => Problem(statusCode: StatusCodes.Status502BadGateway, title: "Garmin request failed."),
        };
}
