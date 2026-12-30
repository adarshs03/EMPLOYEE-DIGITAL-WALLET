namespace Wallet.Api.Entities;

public class LedgerEntry
{
    public long Id { get; set; }
    public long TransactionId { get; set; }
    public int WalletId { get; set; }
    public string Direction { get; set; } = "";
    public decimal Amount { get; set; }
    public decimal BalanceAfter { get; set; }
    public DateTime CreatedAt { get; set; }
    public WalletTransaction Transaction { get; set; } = null!;
    public WalletAccount Wallet { get; set; } = null!;
}
