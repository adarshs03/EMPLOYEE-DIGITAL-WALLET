using Microsoft.EntityFrameworkCore;
using Npgsql;
using Wallet.Api.Data;
using Wallet.Api.Entities;

namespace Wallet.Api.Services;

public class DailySummaryService(
    IServiceScopeFactory scopeFactory,
    ILogger<DailySummaryService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await GenerateCompletedSummariesAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to generate daily transaction summaries.");
            }

            var nowIst = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, IstTime.Zone);
            var nextMidnightIst = nowIst.Date.AddDays(1);
            var nextMidnightUtc = TimeZoneInfo.ConvertTimeToUtc(nextMidnightIst, IstTime.Zone);
            var delay = nextMidnightUtc - DateTime.UtcNow;
            if (delay < TimeSpan.FromMinutes(1))
                delay = TimeSpan.FromMinutes(1);

            await Task.Delay(delay, stoppingToken);
        }
    }

    private async Task GenerateCompletedSummariesAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<WalletDbContext>();
        var (todayStartUtc, _) = IstTime.TodayUtc();

        var firstUtc = await db.WalletTransactions
            .AsNoTracking()
            .OrderBy(x => x.CreatedAt)
            .Select(x => (DateTime?)x.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (!firstUtc.HasValue)
            return;

        var firstIst = TimeZoneInfo.ConvertTimeFromUtc(firstUtc.Value, IstTime.Zone).Date;
        var lastIst = TimeZoneInfo.ConvertTimeFromUtc(todayStartUtc, IstTime.Zone).Date.AddDays(-1);

        for (var dateIst = firstIst; dateIst <= lastIst; dateIst = dateIst.AddDays(1))
        {
            var startUtc = TimeZoneInfo.ConvertTimeToUtc(dateIst, IstTime.Zone);
            var endUtc = TimeZoneInfo.ConvertTimeToUtc(dateIst.AddDays(1), IstTime.Zone);

            var transactions = await db.WalletTransactions
                .AsNoTracking()
                .Where(x => x.CreatedAt >= startUtc && x.CreatedAt < endUtc)
                .ToListAsync(cancellationToken);

            var existing = await db.DailyTransactionSummaries
                .SingleOrDefaultAsync(x => x.SummaryDate == startUtc, cancellationToken);

            var summary = existing ?? new DailyTransactionSummary { SummaryDate = startUtc };
            ApplySummary(summary, transactions);
            summary.GeneratedAt = DateTime.UtcNow;

            if (existing == null)
                db.DailyTransactionSummaries.Add(summary);

            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
            {
                db.ChangeTracker.Clear();
                logger.LogInformation("Daily summary for {SummaryDate} was already generated.", startUtc);
            }
        }

        logger.LogInformation("Daily transaction summaries checked through {LastDate}.", lastIst);
    }

    public static void ApplySummary(DailyTransactionSummary summary, IReadOnlyCollection<WalletTransaction> transactions)
    {
        summary.TransactionCount = transactions.Count;
        summary.TransferCount = transactions.Count(x => x.Type == "Transfer");
        summary.TopUpCount = transactions.Count(x => x.Type == "TopUp");
        summary.ReversalCount = transactions.Count(x => x.Type == "Reversal");
        summary.TransferAmount = transactions.Where(x => x.Type == "Transfer").Sum(x => x.Amount);
        summary.TopUpAmount = transactions.Where(x => x.Type == "TopUp").Sum(x => x.Amount);
        summary.ReversalAmount = transactions.Where(x => x.Type == "Reversal").Sum(x => x.Amount);
    }
}
