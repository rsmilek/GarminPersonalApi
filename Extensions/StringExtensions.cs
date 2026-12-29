using System.Globalization;

namespace GarminPersonalApi.Extensions;

public static class StringExtensions
{
    public static bool TryParseIsoDate(this string? value, out DateOnly date) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
}
