namespace Wallet.Api.Services;

public static class MoneyRules
{
    public static bool IsValidAmount(decimal amount)
    {
        if (amount <= 0) return false;
        var cents = decimal.Round(amount, 2, MidpointRounding.ToEven);
        return cents == amount;
    }
}
