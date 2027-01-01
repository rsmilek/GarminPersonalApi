# GarminPersonalApi

ASP.NET Core Web API (.NET 10) that proxies selected data from the Garmin Personal API. It exposes simple endpoints for daily steps, activity types, and activity lists, and handles Garmin token acquisition and refresh internally.

## Endpoints

| Method | Route | Query parameters | Garmin source |
|--------|-------|------------------|---------------|
| GET | `/api/steps/daily` | `startDate`, `endDate` (`yyyy-MM-dd`, start must not be after end) | Daily steps summary |
| GET | `/api/activity/types` | none | Activity types list |
| GET | `/api/activities` | `activityType` (required), `startDate`, `endDate` (`yyyy-MM-dd`) | Activity search |

Garmin errors are mapped to problem responses: timeout returns 504, rate limit returns 429, and other upstream failures or authentication problems return 502.

## MCP server

An MCP server (Streamable HTTP, stateless, no authentication, intended for localhost only) is exposed at `/mcp`.

| Tool | Arguments | Result |
|------|-----------|--------|
| `get_steps_summary` | `startDate`, `endDate` (`yyyy-MM-dd`) | Total steps, average per day, distance in km |
| `get_distance_summary` | `activityTypes` (Garmin keys, e.g. `running`, `walking`, `lap_swimming`, `cycling`), `startDate`, `endDate` | Total km, activity count, duration in hours |
| `list_activity_types` | none | Valid Garmin activity type keys |

Ranges are limited to about 5 years. Long ranges are split into 28-day windows (steps) and pages of 100 activities (distance); requests run sequentially to limit rate limiting.

VS Code `mcp.json`:

```json
{
  "servers": {
    "garmin": { "type": "http", "url": "http://localhost:5013/mcp" }
  }
}
```

## Prerequisites

- .NET 10 SDK
- A Garmin Personal API key (see Configuration)

## Configuration

Settings are in the `Garmin` section of [appsettings.json](appsettings.json):

| Key | Description |
|-----|-------------|
| `Garmin:BaseUrl` | Garmin Personal API base URL (`https://personal.connectapi.garmin.com`) |
| `Garmin:ApiKey` | Your Garmin Personal API key. Required. |
| `Garmin:TimeoutSeconds` | Upstream request timeout, 1 to 600 seconds (default 30) |

The placeholder `ApiKey` value must be replaced. Do not commit real keys.

To get a Personal API key, follow the instructions at the [Garmin Personal API page](https://developer.garmin.com/gc-developer-program/personal/personal-api/).

Store the key locally, outside source control, in one of these ways:

- Create `appsettings.Local.json` in the project root. This file is git-ignored and loaded automatically:

  ```json
  {
    "Garmin": {
      "ApiKey": "YOUR_GARMIN_PERSONAL_API_KEY"
    }
  }
  ```

- Set an environment variable: `Garmin__ApiKey=YOUR_GARMIN_PERSONAL_API_KEY`.

## Build and run

Build:

```powershell
dotnet build
```

Run with the `http` profile (listens on `http://localhost:5013`, Development environment):

```powershell
dotnet run --launch-profile http
```

In Development, the OpenAPI document is served at `/openapi/v1.json` and the [Scalar API reference](http://localhost:5013/scalar/v1) is available at http://localhost:5013/scalar/v1.

Example request, also available in [GarminPersonalApi.http](GarminPersonalApi.http):

```http
GET http://localhost:5013/api/steps/daily?startDate=2026-12-01&endDate=2026-12-07
Accept: application/json
```

## Project structure

- `Controllers/GarminController.cs`: HTTP endpoints and error mapping.
- `Garmin/GarminApiService.cs`: builds Garmin requests and deserializes responses (`IGarminClient`).
- `Garmin/ActivityStatsService.cs`: aggregates steps and distance over long periods.
- `Mcp/GarminMcpTools.cs`: MCP tools.
- `Garmin/GarminClient.cs`: HTTP transport and status-code handling.
- `Garmin/GarminTokenProvider.cs`: caches the Garmin access token and requests a new one when needed.
- `Garmin/GarminAuthHandler.cs`: `DelegatingHandler` that adds the Bearer token and retries once on 401/403.
- `Garmin/GarminServiceCollectionExtensions.cs`: dependency injection registration (`AddGarminClient`).
- `Models/`: response models (`DailySteps`, `ActivityType`, `Activity`, `GarminTypeInfo`).
