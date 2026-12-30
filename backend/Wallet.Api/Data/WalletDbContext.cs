using Microsoft.EntityFrameworkCore;
using Wallet.Api.Entities;

namespace Wallet.Api.Data;

public class WalletDbContext(DbContextOptions<WalletDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<WalletAccount> Wallets => Set<WalletAccount>();
    public DbSet<WalletTransaction> WalletTransactions => Set<WalletTransaction>();
    public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();
    public DbSet<DailyTransactionSummary> DailyTransactionSummaries => Set<DailyTransactionSummary>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>(e =>
        {
            e.HasIndex(x => x.Username).IsUnique();
            e.Property(x => x.Username).HasMaxLength(100);
            e.Property(x => x.FullName).HasMaxLength(200);
            e.Property(x => x.Role).HasMaxLength(20);
        });
        b.Entity<WalletAccount>(e =>
        {
            e.HasIndex(x => x.UserId).IsUnique();
            e.Property(x => x.Balance).HasPrecision(18, 2);
            e.Property(x => x.Status).HasMaxLength(20).HasDefaultValue("Active");
            e.ToTable(t => t.HasCheckConstraint("CK_Wallets_Balance_NonNegative", "\"Balance\" >= 0"));
            e.HasOne(x => x.User).WithOne(x => x.Wallet).HasForeignKey<WalletAccount>(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<WalletTransaction>(e =>
        {
            e.HasIndex(x => new { x.InitiatedByUserId, x.RequestId }).IsUnique();
            e.HasIndex(x => new { x.FromWalletId, x.CreatedAt });
            e.HasIndex(x => new { x.ToWalletId, x.CreatedAt });
            e.HasIndex(x => x.ReversalOfTransactionId).IsUnique();
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.Note).HasMaxLength(500);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Transactions_DifferentWallets", "\"FromWalletId\" IS NULL OR \"FromWalletId\" <> \"ToWalletId\"");
                t.HasCheckConstraint("CK_Transactions_Amount_Positive", "\"Amount\" > 0");
            });
            e.HasOne(x => x.FromWallet).WithMany().HasForeignKey(x => x.FromWalletId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ToWallet).WithMany().HasForeignKey(x => x.ToWalletId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.InitiatedBy).WithMany().HasForeignKey(x => x.InitiatedByUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ReversalOfTransaction).WithMany().HasForeignKey(x => x.ReversalOfTransactionId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<LedgerEntry>(e =>
        {
            e.HasIndex(x => new { x.WalletId, x.CreatedAt });
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.BalanceAfter).HasPrecision(18, 2);
            e.Property(x => x.Direction).HasMaxLength(10);
            e.ToTable(t => t.HasCheckConstraint("CK_Ledger_Amount_Positive", "\"Amount\" > 0"));
            e.HasOne(x => x.Transaction).WithMany(x => x.LedgerEntries).HasForeignKey(x => x.TransactionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Wallet).WithMany().HasForeignKey(x => x.WalletId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<DailyTransactionSummary>(e =>
        {
            e.HasIndex(x => x.SummaryDate).IsUnique();
            e.Property(x => x.TransferAmount).HasPrecision(18, 2);
            e.Property(x => x.TopUpAmount).HasPrecision(18, 2);
            e.Property(x => x.ReversalAmount).HasPrecision(18, 2);
        });
    }
}
