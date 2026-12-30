using Wallet.Api.Services;

namespace Wallet.Tests;

public class IstTimeTests
{
    [Fact]
    public void NoDateFiltersLeaveHistoryUnbounded()
    {
        var (start, end) = IstTime.DateRangeUtc(null, null);

        Assert.Null(start);
        Assert.Null(end);
    }

    [Fact]
    public void DateFiltersUseInclusiveIstDays()
    {
        var from = new DateTime(2026, 12, 30);
        var to = new DateTime(2026, 12, 30);

        var (start, end) = IstTime.DateRangeUtc(from, to);

        Assert.Equal(new DateTime(2026, 12, 29, 18, 30, 0, DateTimeKind.Utc), start);
        Assert.Equal(new DateTime(2026, 12, 30, 18, 30, 0, DateTimeKind.Utc), end);
    }
}
