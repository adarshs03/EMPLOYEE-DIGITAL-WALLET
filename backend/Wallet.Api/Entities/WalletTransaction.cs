namespace Wallet.Api.Entities;

public class WalletTransaction
{
    public long Id { get; set; }
    public string Type { get; set; } = "";
    public int? FromWalletId { get; set; }
    public int ToWalletId { get; set; }
    public decimal Amount { get; set; }
    public int InitiatedByUserId { get; set; }
    public Guid RequestId { get; set; }
    public long? ReversalOfTransactionId { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
    public WalletAccount? FromWallet { get; set; }
    public WalletAccount ToWallet { get; set; } = null!;
    public User InitiatedBy { get; set; } = null!;
    public WalletTransaction? ReversalOfTransaction { get; set; }
    public ICollection<LedgerEntry> LedgerEntries { get; set; } = new List<LedgerEntry>();
}
