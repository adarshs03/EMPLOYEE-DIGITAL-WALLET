namespace Wallet.Api.Entities;

public class WalletAccount
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public decimal Balance { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string Status { get; set; } = "Active";
    public User User { get; set; } = null!;
}
