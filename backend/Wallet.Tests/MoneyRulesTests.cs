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
}
