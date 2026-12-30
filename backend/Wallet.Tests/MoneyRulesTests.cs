using Wallet.Api.Services;

namespace Wallet.Tests;

public class MoneyRulesTests
{
    [Theory]
    [InlineData("100.00", true)]
    [InlineData("100.01", true)]
    [InlineData("0", false)]
    [InlineData("-1", false)]
    [InlineData("1.001", false)]
    public void ValidatesAmount(string text, bool expected)
    {
        Assert.Equal(expected, MoneyRules.IsValidAmount(decimal.Parse(text)));
    }

    [Fact]
    public void RejectsOverdraft()
    {
        Assert.False(MoneyRules.HasSufficientBalance(100m, 100.01m));
    }

    [Fact]
    public void AllowsExactDailyLimit()
    {
        Assert.True(MoneyRules.IsWithinDailyLimit(9500m, 500m));
    }

    [Fact]
    public void RejectsDailyLimitExceeding()
    {
        Assert.False(MoneyRules.IsWithinDailyLimit(9500m, 501m));
    }

    [Fact]
    public void DetectsSelfTransfer()
    {
        Assert.True(MoneyRules.IsSelfTransfer(7, 7));
        Assert.False(MoneyRules.IsSelfTransfer(7, 8));
    }

    [Fact]
    public void RejectsFrozenWalletPair()
    {
        Assert.False(MoneyRules.AreWalletsActive("Active", "Frozen"));
    }
}
