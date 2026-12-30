using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Wallet.Api.Data;
using Wallet.Api.Dtos;
using Wallet.Api.Entities;
using Wallet.Api.Services;

namespace Wallet.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
public class AdminController(WalletDbContext db, MoneyService money) : ControllerBase
{
    [HttpPost("employees")]
    public async Task<IActionResult> CreateEmployee(CreateEmployeeRequest request)
    {
        var username = request.Username?.Trim();
        var fullName = request.FullName?.Trim();
        if (string.IsNullOrWhiteSpace(username) || username.Length > 100 ||
            string.IsNullOrWhiteSpace(fullName) || fullName.Length > 200 ||
            string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
            throw new AppException("VALIDATION_ERROR", "Username and full name are required.", 400);
        if (request.InitialBalance < 0 || !MoneyRules.IsValidAmount(request.InitialBalance) && request.InitialBalance != 0)
            throw new AppException("INVALID_AMOUNT", "Initial balance must be non-negative and have at most 2 decimal places.", 422);
        if (await db.Users.AnyAsync(x => x.Username == username))
            throw new AppException("VALIDATION_ERROR", "Username already exists.", 409);
        var strategy = db.Database.CreateExecutionStrategy();
        var result = await strategy.ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync();
            try
            {
                if (await db.Users.AnyAsync(x => x.Username == username))
                    throw new AppException("VALIDATION_ERROR", "Username already exists.", 409);
                var user = new User { Username = username, FullName = fullName,
                    Role = "Employee", CreatedAt = DateTime.UtcNow };
                user.PasswordHash = new PasswordHasher<User>().HashPassword(user, request.Password);
                db.Users.Add(user);
                await db.SaveChangesAsync();
                var wallet = new WalletAccount { UserId = user.Id, Balance = request.InitialBalance,
                    UpdatedAt = DateTime.UtcNow, Status = "Active" };
                db.Wallets.Add(wallet);
                await db.SaveChangesAsync();
                if (request.InitialBalance > 0)
                {
                    var tx = new WalletTransaction { Type = "TopUp", FromWalletId = null, ToWalletId = wallet.Id,
                        Amount = request.InitialBalance, InitiatedByUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!),
                        RequestId = Guid.NewGuid(), Note = "Initial employee balance", CreatedAt = DateTime.UtcNow };
                    db.WalletTransactions.Add(tx);
                    await db.SaveChangesAsync();
                    db.LedgerEntries.Add(new LedgerEntry { TransactionId = tx.Id, WalletId = wallet.Id,
                        Direction = "Credit", Amount = request.InitialBalance, BalanceAfter = request.InitialBalance, CreatedAt = DateTime.UtcNow });
                    await db.SaveChangesAsync();
                }
                await transaction.CommitAsync();
                return new { userId = user.Id, walletId = wallet.Id };
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
            {
                await transaction.RollbackAsync();
                throw new AppException("VALIDATION_ERROR", "Username already exists.", 409);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        });
        return Ok(result);
    }

    [HttpPost("wallets/{userId}/topup")]
    public async Task<IActionResult> TopUp(int userId, TopUpRequest request)
    {
        var adminId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await money.TopUpAsync(adminId, userId, request.RequestId, request.Amount, request.Note);
        return Ok(new { transactionId = result.TransactionId, balance = result.ReceiverBalance });
    }

    [HttpPut("wallets/{userId}/status")]
    public async Task<IActionResult> SetStatus(int userId, StatusRequest request)
    {
        if (request.Status != "Active" && request.Status != "Frozen")
            throw new AppException("VALIDATION_ERROR", "Status must be Active or Frozen.", 400);
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var tx = await db.Database.BeginTransactionAsync();
            var walletId = await db.Wallets.Where(x => x.UserId == userId).Select(x => x.Id).SingleOrDefaultAsync();
            if (walletId == 0) throw new AppException("NOT_FOUND", "Wallet not found.", 404);
            var wallet = (await db.Wallets.FromSqlInterpolated($"SELECT * FROM \"Wallets\" WHERE \"Id\" = {walletId} FOR UPDATE").ToListAsync()).Single();
            wallet.Status = request.Status;
            wallet.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        });
        return Ok(new { status = request.Status });
    }

    [HttpPost("transactions/{id}/reverse")]
    public async Task<IActionResult> Reverse(long id)
    {
        var adminId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var original = await db.WalletTransactions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id)
            ?? throw new AppException("NOT_FOUND", "Transaction not found.", 404);
        if (original.Type != "Transfer") throw new AppException("VALIDATION_ERROR", "Only transfers can be reversed.", 400);
        var originalSenderId = original.FromWalletId ?? throw new AppException("VALIDATION_ERROR", "Invalid transaction.", 400);
        var ids = new[] { originalSenderId, original.ToWalletId }.OrderBy(x => x).ToArray();
        var strategy = db.Database.CreateExecutionStrategy();
        return Ok(await strategy.ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var tx = await db.Database.BeginTransactionAsync();
            try
            {
                var locked = new List<WalletAccount>();
                foreach (var walletId in ids)
                    locked.Add((await db.Wallets.FromSqlInterpolated($"SELECT * FROM \"Wallets\" WHERE \"Id\" = {walletId} FOR UPDATE").ToListAsync()).Single());
                if (await db.WalletTransactions.AnyAsync(x => x.ReversalOfTransactionId == id))
                    throw new AppException("REQUEST_ID_CONFLICT", "This transaction has already been reversed.", 409);
                var sender = locked.Single(x => x.Id == original.ToWalletId);
                var receiver = locked.Single(x => x.Id == originalSenderId);
                if (sender.Status != "Active" || receiver.Status != "Active")
                    throw new AppException("WALLET_FROZEN", "A wallet is frozen.", 422);
                if (sender.Balance < original.Amount)
                    throw new AppException("INSUFFICIENT_BALANCE", "Receiver lacks balance for reversal.", 422);
                sender.Balance -= original.Amount;
                receiver.Balance += original.Amount;
                sender.UpdatedAt = receiver.UpdatedAt = DateTime.UtcNow;
                var reversal = new WalletTransaction { Type = "Reversal", FromWalletId = sender.Id, ToWalletId = receiver.Id,
                    Amount = original.Amount, InitiatedByUserId = adminId, RequestId = Guid.NewGuid(),
                    ReversalOfTransactionId = original.Id, Note = $"Reversal of transaction {original.Id}", CreatedAt = DateTime.UtcNow };
                db.WalletTransactions.Add(reversal);
                await db.SaveChangesAsync();
                db.LedgerEntries.AddRange(
                    new LedgerEntry { TransactionId = reversal.Id, WalletId = sender.Id, Direction = "Debit", Amount = original.Amount, BalanceAfter = sender.Balance, CreatedAt = DateTime.UtcNow },
                    new LedgerEntry { TransactionId = reversal.Id, WalletId = receiver.Id, Direction = "Credit", Amount = original.Amount, BalanceAfter = receiver.Balance, CreatedAt = DateTime.UtcNow });
                await db.SaveChangesAsync();
                await tx.CommitAsync();
                return new { transactionId = reversal.Id };
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
            {
                await tx.RollbackAsync();
                throw new AppException("REQUEST_ID_CONFLICT", "This transaction has already been reversed.", 409);
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }
        }));
    }
}
