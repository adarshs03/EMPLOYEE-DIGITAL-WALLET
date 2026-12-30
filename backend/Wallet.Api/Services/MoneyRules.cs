namespace Wallet.Api.Services;

public static class MoneyRules
{
    public const decimal DailyTransferLimit = 10000m;

    public static bool IsValidAmount(decimal amount)
    {
        if (amount <= 0 || amount > 9999999999999999.99m) return false;
        var cents = decimal.Round(amount, 2, MidpointRounding.ToEven);
        return cents == amount;
    }

    public static bool HasSufficientBalance(decimal balance, decimal amount) => balance >= amount;

    public static bool IsWithinDailyLimit(decimal usedToday, decimal amount) =>
        usedToday + amount <= DailyTransferLimit;

    public static bool IsSelfTransfer(int senderWalletId, int receiverWalletId) =>
        senderWalletId == receiverWalletId;

    public static bool AreWalletsActive(string senderStatus, string receiverStatus) =>
        senderStatus == "Active" && receiverStatus == "Active";
}
