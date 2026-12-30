using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Wallet.Api.Data;
using Wallet.Api.Services;

namespace Wallet.Api.Controllers;

[ApiController]
[Route("api/wallet")]
[Authorize(Roles = "Employee")]
public class WalletController(WalletDbContext db) : ControllerBase
{
    [HttpGet("me")]
    public async Task<WalletSnapshot> Me()
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var wallet = await db.Wallets.Include(x => x.User).SingleAsync(x => x.UserId == userId);
        var (start, end) = IstTime.TodayUtc();
        var used = await db.WalletTransactions
            .Where(x => x.FromWalletId == wallet.Id && x.Type == "Transfer" && x.CreatedAt >= start && x.CreatedAt < end)
            .SumAsync(x => (decimal?)x.Amount) ?? 0m;
        return new WalletSnapshot(wallet.Balance, wallet.Status, used, 10000m - used);
    }

    public record WalletSnapshot(decimal Balance, string Status, decimal UsedToday, decimal RemainingToday);
}
