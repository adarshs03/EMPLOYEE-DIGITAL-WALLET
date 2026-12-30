using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Wallet.Api.Data;

namespace Wallet.Api.Controllers;

[ApiController]
[Route("api/employees")]
[Authorize]
public class EmployeesController(WalletDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var currentId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var employees = await db.Users
            .Where(x => x.Role == "Employee")
            .Select(x => new { x.Id, x.Username, x.FullName })
            .ToListAsync();
        return Ok(employees);
    }
}
