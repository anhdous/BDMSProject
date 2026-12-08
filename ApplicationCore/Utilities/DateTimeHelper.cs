namespace ApplicationCore.Utilities;

public static class DateTimeHelper
{
    private static readonly TimeZoneInfo CentralTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById("America/Chicago");

    public static DateTime GetCentralTime()
    {
        return TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow,
            CentralTimeZone
        );
    }

    public static DateOnly GetCentralDate()
    {
        return DateOnly.FromDateTime(GetCentralTime());
    }
}