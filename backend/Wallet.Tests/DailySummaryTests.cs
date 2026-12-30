using Wallet.Api.Entities;
using Wallet.Api.Services;

namespace Wallet.Tests;

public class DailySummaryTests
{
    [Fact]
    public void BuildsSummaryTotalsByTransactionType()
    {
        var transactions = new[]
        {
            new WalletTransaction { Type = "Transfer", Amount = 1200m },
            new WalletTransaction { Type = "Transfer", Amount = 800m },
            new WalletTransaction { Type = "TopUp", Amount = 5000m },
            new WalletTransaction { Type = "Reversal", Amount = 400m }
        };
        var summary = new DailyTransactionSummary();

        DailySummaryService.ApplySummary(summary, transactions);

        Assert.Equal(4, summary.TransactionCount);
        Assert.Equal(2, summary.TransferCount);
        Assert.Equal(1, summary.TopUpCount);
        Assert.Equal(1, summary.ReversalCount);
        Assert.Equal(2000m, summary.TransferAmount);
        Assert.Equal(5000m, summary.TopUpAmount);
        Assert.Equal(400m, summary.ReversalAmount);
    }
}
