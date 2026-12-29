namespace QuranSchool.Application.Common;

/// <summary>The date at the school, which can differ from the date of the server.</summary>
public static class SchoolDate
{
    // The time of Québec
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");

    public static DateOnly Today => At(DateTime.UtcNow);

    public static DateOnly At(DateTime utc) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utc, Zone));
}
