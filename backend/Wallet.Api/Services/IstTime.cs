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

    public static (DateTime? StartUtc, DateTime? EndUtc) DateRangeUtc(DateTime? from, DateTime? to)
    {
        var startUtc = from.HasValue
            ? TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(from.Value.Date, DateTimeKind.Unspecified), Zone)
            : (DateTime?)null;
        var endUtc = to.HasValue
            ? TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(to.Value.Date.AddDays(1), DateTimeKind.Unspecified), Zone)
            : (DateTime?)null;
        return (startUtc, endUtc);
    }
}
