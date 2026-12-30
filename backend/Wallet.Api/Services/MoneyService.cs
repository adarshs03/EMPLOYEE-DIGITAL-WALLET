using Microsoft.EntityFrameworkCore;
using Npgsql;
using Wallet.Api.Data;
using Wallet.Api.Entities;
using Wallet.Api.Services;

namespace Wallet.Api.Services;

public record OperationResult(long TransactionId, decimal SenderBalance, decimal ReceiverBalance);

public class MoneyService(WalletDbContext db, ILogger<MoneyService> logger)
{
    public async Task<OperationResult> TransferAsync(int userId, Guid requestId, int toUserId, decimal amount, string? note)
    {
        if (requestId == Guid.Empty) throw new AppException("INVALID_REQUEST", "RequestId is required.", 422);
        if (!MoneyRules.IsValidAmount(amount)) throw new AppException("INVALID_AMOUNT", "Amount must be positive and have at most 2 decimal places.", 422);
        if (note?.Length > 500) throw new AppException("INVALID_NOTE", "Note cannot exceed 500 characters.", 422);
        var senderId = await db.Wallets.Where(x => x.UserId == userId).Select(x => x.Id).SingleOrDefaultAsync();
        var receiverId = await db.Wallets.Where(x => x.UserId == toUserId).Select(x => x.Id).SingleOrDefaultAsync();
        if (senderId == 0) throw new AppException("NOT_FOUND", "Sender wallet not found.", 404);
        if (receiverId == 0) throw new AppException("NOT_FOUND", "Receiver wallet not found.", 404);
        if (MoneyRules.IsSelfTransfer(senderId, receiverId))
            throw new AppException("SELF_TRANSFER", "You cannot transfer money to yourself.", 400);

        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var tx = await db.Database.BeginTransactionAsync();
            try
            {
                var ids = new[] { senderId, receiverId }.OrderBy(x => x).ToArray();
                WalletAccount[] locked = new WalletAccount[2];
                for (var i = 0; i < ids.Length; i++)
                    locked[i] = (await db.Wallets.FromSqlInterpolated($"SELECT * FROM \"Wallets\" WHERE \"Id\" = {ids[i]} FOR UPDATE").ToListAsync()).Single();
                var lockedSender = locked.Single(x => x.Id == senderId);
                var lockedReceiver = locked.Single(x => x.Id == receiverId);

                var existing = await db.WalletTransactions
                    .SingleOrDefaultAsync(x => x.InitiatedByUserId == userId && x.RequestId == requestId);
                if (existing != null)
                {
                    if (existing.Type != "Transfer" || existing.FromWalletId != lockedSender.Id ||
                        existing.ToWalletId != lockedReceiver.Id || existing.Amount != amount)
                        throw new AppException("REQUEST_ID_CONFLICT", "This RequestId was already used with different transfer data.", 409);
                    await tx.CommitAsync();
                    logger.LogInformation("Transfer request {RequestId} replayed by user {UserId}: idem", requestId, userId);
                    return new OperationResult(existing.Id, lockedSender.Balance, lockedReceiver.Balance);
                }
                if (!MoneyRules.AreWalletsActive(lockedSender.Status, lockedReceiver.Status))
                    throw new AppException("WALLET_FROZEN", "The sender or receiver wallet is frozen.", 422);
                if (!MoneyRules.HasSufficientBalance(lockedSender.Balance, amount))
                    throw new AppException("INSUFFICIENT_BALANCE", "Insufficient wallet balance.", 422);
                var (startUtc, endUtc) = IstTime.TodayUtc();
                var usedToday = await db.WalletTransactions
                    .Where(x => x.FromWalletId == lockedSender.Id && x.Type == "Transfer" && x.CreatedAt >= startUtc && x.CreatedAt < endUtc)
                    .SumAsync(x => (decimal?)x.Amount) ?? 0m;
                if (!MoneyRules.IsWithinDailyLimit(usedToday, amount))
                    throw new AppException("DAILY_LIMIT_EXCEEDED", "Daily transfer limit of 10000 exceeded.", 422);

                lockedSender.Balance -= amount;
                lockedReceiver.Balance += amount;
                lockedSender.UpdatedAt = lockedReceiver.UpdatedAt = DateTime.UtcNow;
                var created = new WalletTransaction
                {
                    Type = "Transfer", FromWalletId = lockedSender.Id, ToWalletId = lockedReceiver.Id,
                    Amount = amount, InitiatedByUserId = userId, RequestId = requestId,
                    Note = note, CreatedAt = DateTime.UtcNow
                };
                db.WalletTransactions.Add(created);
                await db.SaveChangesAsync();
                db.LedgerEntries.AddRange(
                    new LedgerEntry { TransactionId = created.Id, WalletId = lockedSender.Id, Direction = "Debit", Amount = amount, BalanceAfter = lockedSender.Balance, CreatedAt = DateTime.UtcNow },
                    new LedgerEntry { TransactionId = created.Id, WalletId = lockedReceiver.Id, Direction = "Credit", Amount = amount, BalanceAfter = lockedReceiver.Balance, CreatedAt = DateTime.UtcNow });
                await db.SaveChangesAsync();
                await tx.CommitAsync();
                logger.LogInformation("Transfer completed. UserId={UserId} RequestId={RequestId} Amount={Amount}", userId, requestId, amount);
                return new OperationResult(created.Id, lockedSender.Balance, lockedReceiver.Balance);
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
            {
                await tx.RollbackAsync();
                db.ChangeTracker.Clear();
                var existing = await db.WalletTransactions
                    .SingleOrDefaultAsync(x => x.InitiatedByUserId == userId && x.RequestId == requestId);
                if (existing != null)
                {
                    var senderAfter = await db.Wallets.SingleAsync(x => x.Id == existing.FromWalletId);
                    var receiverAfter = await db.Wallets.SingleAsync(x => x.Id == existing.ToWalletId);
                    if (existing.Type != "Transfer" || existing.Amount != amount || existing.ToWalletId != receiverId)
                        throw new AppException("REQUEST_ID_CONFLICT", "This RequestId was already used with different transfer data.", 409);
                    return new OperationResult(existing.Id, senderAfter.Balance, receiverAfter.Balance);
                }
                throw;
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        });
    }

    public async Task<OperationResult> TopUpAsync(int adminUserId, int toUserId, Guid requestId, decimal amount, string? note)
    {
        if (requestId == Guid.Empty) throw new AppException("INVALID_REQUEST", "RequestId is required.", 422);
        if (!MoneyRules.IsValidAmount(amount)) throw new AppException("INVALID_AMOUNT", "Amount must be positive and have at most 2 decimal places.", 422);
        if (note?.Length > 500) throw new AppException("INVALID_NOTE", "Note cannot exceed 500 characters.", 422);
        var walletId = await db.Wallets.Where(x => x.UserId == toUserId).Select(x => x.Id).SingleOrDefaultAsync();
        if (walletId == 0) throw new AppException("NOT_FOUND", "Wallet not found.", 404);
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var tx = await db.Database.BeginTransactionAsync();
            try
            {
                var locked = (await db.Wallets.FromSqlInterpolated($"SELECT * FROM \"Wallets\" WHERE \"Id\" = {walletId} FOR UPDATE").ToListAsync()).Single();
                var existing = await db.WalletTransactions.SingleOrDefaultAsync(x => x.InitiatedByUserId == adminUserId && x.RequestId == requestId);
                if (existing != null)
                {
                    if (existing.Type != "TopUp" || existing.ToWalletId != locked.Id || existing.Amount != amount)
                        throw new AppException("REQUEST_ID_CONFLICT", "This RequestId was already used with different top-up data.", 409);
                    await tx.CommitAsync();
                    return new OperationResult(existing.Id, 0, locked.Balance);
                }
                if (locked.Status != "Active") throw new AppException("WALLET_FROZEN", "The wallet is frozen.", 422);
                locked.Balance += amount;
                locked.UpdatedAt = DateTime.UtcNow;
                var created = new WalletTransaction
                {
                    Type = "TopUp", FromWalletId = null, ToWalletId = locked.Id,
                    Amount = amount, InitiatedByUserId = adminUserId, RequestId = requestId,
                    Note = note, CreatedAt = DateTime.UtcNow
                };
                db.WalletTransactions.Add(created);
                await db.SaveChangesAsync();
                db.LedgerEntries.Add(new LedgerEntry
                {
                    TransactionId = created.Id, WalletId = locked.Id, Direction = "Credit",
                    Amount = amount, BalanceAfter = locked.Balance, CreatedAt = DateTime.UtcNow
                });
                await db.SaveChangesAsync();
                await tx.CommitAsync();
                logger.LogInformation("Top-up completed. Admin={UserId} RequestId={RequestId} Amount={Amount}", adminUserId, requestId, amount);
                return new OperationResult(created.Id, 0, locked.Balance);
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
            {
                await tx.RollbackAsync();
                db.ChangeTracker.Clear();
                var existing = await db.WalletTransactions.SingleOrDefaultAsync(x => x.InitiatedByUserId == adminUserId && x.RequestId == requestId);
                if (existing != null)
                {
                    if (existing.Type != "TopUp" || existing.ToWalletId != walletId || existing.Amount != amount)
                        throw new AppException("REQUEST_ID_CONFLICT", "This RequestId was already used with different top-up data.", 409);
                    var balance = await db.Wallets.Where(x => x.Id == walletId).Select(x => x.Balance).SingleAsync();
                    return new OperationResult(existing.Id, 0, balance);
                }
                throw;
            }
            catch { await tx.RollbackAsync(); throw; }
        });
    }
}
