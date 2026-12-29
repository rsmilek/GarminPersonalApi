using System.ComponentModel.DataAnnotations;

namespace GarminPersonalApi.Garmin;

public sealed class GarminOptions
{
    public const string SectionName = "Garmin";

    [Required]
    [Url]
    public string BaseUrl { get; set; } = "https://personal.connectapi.garmin.com";

    [Required]
    [MinLength(1)]
    public string ApiKey { get; set; } = string.Empty;

    [Range(1, 300)]
    public int TimeoutSeconds { get; set; } = 30;
}
