using System.Globalization;

namespace GarminPersonalApi.Extensions;

public static class DateOnlyExtensions
{
    public static string ToIsoString(this DateOnly date) =>
        date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
