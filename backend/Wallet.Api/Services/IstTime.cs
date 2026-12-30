using System.Globalization;

namespace Wallet.Api.Services;

public static class IstTime
{
    public static TimeZoneInfo Zone { get; } = TimeZoneInfo.FindSystemTimeZoneById(
        OperatingSystem.IsWindows() ? "India Standard Time" : "Asia/Kolkata");

    public static (DateTime StartUtc, DateTime EndUtc) TodayUtc()
    {
        var nowIst = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zone);
        var startIst = nowIst.Date;
        var endIst = startIst.AddDays(1);
        return (TimeZoneInfo.ConvertTimeToUtc(startIst, Zone),
            TimeZoneInfo.ConvertTimeToUtc(endIst, Zone));
    }

    public static (DateTime StartUtc, DateTime EndUtc) DateRangeUtc(DateTime? from, DateTime? to)
    {
        var start = from?.Date;
        var endDate = to?.Date;
        if (start == null)
            start = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zone).Date;
        var end = (endDate ?? start.Value).AddDays(1);
        var startUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(start.Value, DateTimeKind.Unspecified), Zone);
        var endUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(end, DateTimeKind.Unspecified), Zone);
        return (startUtc, endUtc);
    }
}
