using System.ComponentModel;
using GarminPersonalApi.Extensions;
using GarminPersonalApi.Garmin;
using GarminPersonalApi.Models;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace GarminPersonalApi.Mcp;

[McpServerToolType]
public sealed class GarminMcpTools(
    ActivityStatsService statsService, 
    IGarminClient garminClient,
    ILogger<GarminMcpTools> logger)
{
    [McpServerTool(Name = "get_steps_summary", ReadOnly = true)]
    [Description("Total steps, average steps per day and walked distance in km for a date range (max about 5 years).")]
    public Task<StepsSummary> GetStepsSummary(
        [Description("First day, format yyyy-MM-dd.")] string startDate,
        [Description("Last day (inclusive), format yyyy-MM-dd.")] string endDate,
        CancellationToken cancellationToken) =>
        RunAsync(nameof(GetStepsSummary), async () =>
        {
            var (start, end) = ParseRange(startDate, endDate);
            return await statsService.GetStepsSummaryAsync(start, end, cancellationToken);
        });

    [McpServerTool(Name = "get_distance_summary", ReadOnly = true)]
    [Description("Total distance in km, activity count and duration for one or more Garmin activity types in a date range (max about 5 years). Use list_activity_types for valid keys.")]
    public Task<DistanceSummary> GetDistanceSummary(
        [Description("Garmin activity type keys, e.g. walking, running, swimming, cycling. Multiple keys are summed.")] string[] activityTypes,
        [Description("First day, format yyyy-MM-dd.")] string startDate,
        [Description("Last day (inclusive), format yyyy-MM-dd.")] string endDate,
        CancellationToken cancellationToken) =>
        RunAsync(nameof(GetDistanceSummary), async () =>
        {
            var (start, end) = ParseRange(startDate, endDate);
            return await statsService.GetDistanceSummaryAsync(activityTypes, start, end, cancellationToken);
        });

    [McpServerTool(Name = "list_activity_types", ReadOnly = true)]
    [Description("Lists valid Garmin activity type keys for get_distance_summary.")]
    public Task<IReadOnlyList<ActivityType>> ListActivityTypes(CancellationToken cancellationToken) =>
        RunAsync(nameof(ListActivityTypes), () => garminClient.GetActivityTypesAsync(cancellationToken));

    private static (DateOnly Start, DateOnly End) ParseRange(string startDate, string endDate)
    {
        if (!startDate.TryParseIsoDate(out var start))
            throw new McpException("startDate must be a valid ISO date (yyyy-MM-dd).");
        if (!endDate.TryParseIsoDate(out var end))
            throw new McpException("endDate must be a valid ISO date (yyyy-MM-dd).");

        return (start, end);
    }

    // The SDK hides messages of non-MCP exceptions, so expected failures are rethrown as McpException.
    private async Task<T> RunAsync<T>(string toolName, Func<Task<T>> action)
    {
        logger.LogInformation("Starting MCP tool {ToolName}.", toolName);

        try
        {
            return await action();
        }
        catch (McpException ex)
        {
            logger.LogError(ex, "MCP tool {ToolName} failed validation.", toolName);
            throw;
        }
        catch (GarminApiException ex)
        {
            logger.LogError(ex, "MCP tool {ToolName} failed during a Garmin request.", toolName);
            throw new McpException($"Garmin request failed ({ex.Failure}): {ex.Message}", ex);
        }
        catch (ArgumentException ex)
        {
            logger.LogError(ex, "MCP tool {ToolName} failed due to invalid arguments.", toolName);
            throw new McpException(ex.Message, ex);
        }
    }
}
