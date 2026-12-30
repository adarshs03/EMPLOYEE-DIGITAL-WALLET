using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Wallet.Api.Entities;

namespace Wallet.Api.Data;

public static class SeedData
{
    public static async Task InitializeAsync(WalletDbContext db)
    {
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(610424724)");
            var hasher = new PasswordHasher<User>();
            await SeedUserAsync(db, hasher, "admin", "Admin@123", "Administrator", "Admin", null);
            await SeedUserAsync(db, hasher, "rahul", "Emp@123", "Rahul Sharma", "Employee", 15000m);
            await SeedUserAsync(db, hasher, "priya", "Emp@123", "Priya Patel", "Employee", 10000m);
            await SeedUserAsync(db, hasher, "amit", "Emp@123", "Amit Kumar", "Employee", 5000m);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        });
    }

    private static async Task SeedUserAsync(WalletDbContext db, PasswordHasher<User> hasher,
        string username, string password, string fullName, string role, decimal? balance)
    {
        var user = await db.Users.SingleOrDefaultAsync(x => x.Username == username);
        if (user != null) return;
        user = new User
        {
            Username = username, FullName = fullName, Role = role,
            CreatedAt = DateTime.UtcNow
        };
        user.PasswordHash = hasher.HashPassword(user, password);
        db.Users.Add(user);
        await db.SaveChangesAsync();
        if (balance.HasValue)
        {
            var wallet = new WalletAccount
            {
                UserId = user.Id, Balance = balance.Value,
                UpdatedAt = DateTime.UtcNow, Status = "Active"
            };
            db.Wallets.Add(wallet);
            await db.SaveChangesAsync();
            var tx = new WalletTransaction
            {
                Type = "TopUp", FromWalletId = null, ToWalletId = wallet.Id,
                Amount = balance.Value, InitiatedByUserId = user.Id,
                RequestId = Guid.NewGuid(), Note = "Seed opening balance",
                CreatedAt = DateTime.UtcNow
            };
            db.WalletTransactions.Add(tx);
            await db.SaveChangesAsync();
            db.LedgerEntries.Add(new LedgerEntry
            {
                TransactionId = tx.Id, WalletId = wallet.Id, Direction = "Credit",
                Amount = balance.Value, BalanceAfter = balance.Value, CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }
    }
}
