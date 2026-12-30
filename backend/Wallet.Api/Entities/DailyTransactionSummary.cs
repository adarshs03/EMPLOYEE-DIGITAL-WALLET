namespace Wallet.Api.Entities;

public class DailyTransactionSummary
{
    public int Id { get; set; }
    public DateTime SummaryDate { get; set; }
    public int TransactionCount { get; set; }
    public int TransferCount { get; set; }
    public int TopUpCount { get; set; }
    public int ReversalCount { get; set; }
    public decimal TransferAmount { get; set; }
    public decimal TopUpAmount { get; set; }
    public decimal ReversalAmount { get; set; }
    public DateTime GeneratedAt { get; set; }
}
