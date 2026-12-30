using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wallet.Api.Dtos;
using Wallet.Api.Services;

namespace Wallet.Api.Controllers;

[ApiController]
[Route("api/transfers")]
[Authorize(Roles = "Employee")]
public class TransfersController(MoneyService money) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Transfer(TransferRequest request)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await money.TransferAsync(userId, request.RequestId, request.ToUserId, request.Amount, request.Note);
        return Ok(new { transactionId = result.TransactionId, senderBalance = result.SenderBalance, receiverBalance = result.ReceiverBalance });
    }
}
