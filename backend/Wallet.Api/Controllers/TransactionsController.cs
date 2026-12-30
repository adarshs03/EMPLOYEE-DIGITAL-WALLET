using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Wallet.Api.Data;
using Wallet.Api.Services;

namespace Wallet.Api.Controllers;

[ApiController]
[Route("api/transactions")]
[Authorize]
public class TransactionsController(WalletDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] DateTime? from, [FromQuery] DateTime? to,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        if (page < 1) page = 1;
        pageSize = Math.Clamp(pageSize, 1, 100);
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var role = User.FindFirstValue(ClaimTypes.Role);
        var (start, end) = IstTime.DateRangeUtc(from, to);
        var query = db.WalletTransactions.AsNoTracking();
        int? employeeWalletId = null;
        if (start.HasValue) query = query.Where(x => x.CreatedAt >= start.Value);
        if (end.HasValue) query = query.Where(x => x.CreatedAt < end.Value);
        if (role == "Employee")
        {
            employeeWalletId = await db.Wallets.Where(x => x.UserId == userId).Select(x => x.Id).SingleAsync();
            var walletId = employeeWalletId.Value;
            query = query.Where(x => x.FromWalletId == walletId || x.ToWalletId == walletId);
        }
        var total = await query.CountAsync();
        var items = await query.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new
            {
                x.Id, x.Type, x.Amount, x.FromWalletId, x.ToWalletId, x.RequestId,
                x.ReversalOfTransactionId, x.Note, x.CreatedAt,
                Direction = employeeWalletId == null ? null :
                    x.ToWalletId == employeeWalletId ? "Credit" :
                    x.FromWalletId == employeeWalletId ? "Debit" : null
            }).ToListAsync();
        return Ok(new { items, page, pageSize, totalCount = total });
    }
}
