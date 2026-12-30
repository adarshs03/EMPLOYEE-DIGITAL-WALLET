using System.Net.Http.Headers;
using System.Net.Http.Json;

var baseUrls = args.Length == 0
    ? new[] { "http://localhost:5001", "http://localhost:5002" }
    : args;
var connectionString = Environment.GetEnvironmentVariable("WALLET_DB")
    ?? "Host=localhost;Port=5432;Database=employee_wallet;Username=postgres;Password=postgres";
using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };

var adminToken = await LoginAsync(baseUrls[0], "admin", "Admin@123");
http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
var allPassed = true;

allPassed &= await RunBalanceLimitScenario("balance-limit", 5000, 500, 10);
allPassed &= await RunBalanceLimitScenario("daily-limit", 20000, 1000, 10);
allPassed &= await Scenario3Async();
allPassed &= await Scenario4Async();
Console.WriteLine(allPassed ? "FINAL PASS" : "FINAL FAIL");
Environment.ExitCode = allPassed ? 0 : 1;

async Task<bool> RunBalanceLimitScenario(string name, decimal senderBalance, decimal transferAmount, int expectedSuccess)
{
    var stamp = Guid.NewGuid().ToString("N")[..8];
    var sender = await CreateEmployeeAsync($"sender_{name}_{stamp}", senderBalance);
    var receiver = await CreateEmployeeAsync($"receiver_{name}_{stamp}", 0);
    var token = await LoginAsync(baseUrls[0], sender.Username, "Emp@123");
    var urlIndex = 0;
    var tasks = Enumerable.Range(1, 20).Select(async i =>
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var url = baseUrls[urlIndex++ % baseUrls.Length];
        var requestId = Guid.NewGuid();
        var response = await client.PostAsJsonAsync($"{url}/api/transfers",
            new { requestId, toUserId = receiver.Id, amount = transferAmount, note = name });
        return response.IsSuccessStatusCode;
    });
    var results = await Task.WhenAll(tasks);
    var senderCurrent = await GetBalanceAsync(sender.Username);
    var receiverCurrent = await GetBalanceAsync(receiver.Username);
    var successCount = results.Count(x => x);
    var ledgerMatches = await LedgerMatchesAsync(sender.Id) && await LedgerMatchesAsync(receiver.Id);
    var moneyIsConserved = senderCurrent + receiverCurrent == senderBalance;
    var pass = successCount == expectedSuccess && senderCurrent == senderBalance - (expectedSuccess * transferAmount)
        && receiverCurrent == expectedSuccess * transferAmount && moneyIsConserved && ledgerMatches;
    Console.WriteLine($"{name}: {(pass ? "PASS" : "FAIL")} (success={successCount}, sender={senderCurrent}, receiver={receiverCurrent}, ledger={(ledgerMatches ? "ok" : "mismatch")})");
    return pass;
}
async Task<bool> Scenario3Async()
{
    var stamp = Guid.NewGuid().ToString("N")[..8];
    var sender = await CreateEmployeeAsync($"idem_sender_{stamp}", 1000);
    var receiver = await CreateEmployeeAsync($"idem_receiver_{stamp}", 0);
    var token = await LoginAsync(baseUrls[0], sender.Username, "Emp@123");
    var requestId = Guid.NewGuid();
    var tasks = Enumerable.Range(1, 20).Select(async i =>
    {
        using var client = new HttpClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var url = baseUrls[i % baseUrls.Length];
        return await client.PostAsJsonAsync($"{url}/api/transfers",
            new { requestId, toUserId = receiver.Id, amount = 100m, note = "idempotency" });
    });
    var responses = await Task.WhenAll(tasks);
    var bodies = await Task.WhenAll(responses.Select(async response =>
    {
        using (response) return response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<TransferResult>()
            : null;
    }));
    var senderBalance = await GetBalanceAsync(sender.Username);
    var receiverBalance = await GetBalanceAsync(receiver.Username);
    var ledgerMatches = await LedgerMatchesAsync(sender.Id) && await LedgerMatchesAsync(receiver.Id);
    var transactionIds = bodies.Where(x => x != null).Select(x => x!.TransactionId).Distinct().Count();
    var moneyIsConserved = senderBalance + receiverBalance == 1000m;
    var pass = bodies.Count(x => x != null) == 20 && transactionIds == 1
        && senderBalance == 900m && receiverBalance == 100m && moneyIsConserved && ledgerMatches;
    Console.WriteLine($"idempotency: {(pass ? "PASS" : "FAIL")} (sender={senderBalance}, receiver={receiverBalance}, transactions={transactionIds}, ledger={(ledgerMatches ? "ok" : "mismatch")})");
    return pass;
}
async Task<bool> Scenario4Async()
{
    var stamp = Guid.NewGuid().ToString("N")[..8];
    var a = await CreateEmployeeAsync($"counter_a_{stamp}", 5000);
    var b = await CreateEmployeeAsync($"counter_b_{stamp}", 5000);
    var tokenA = await LoginAsync(baseUrls[0], a.Username, "Emp@123");
    var tokenB = await LoginAsync(baseUrls[0], b.Username, "Emp@123");
    var tasks = new List<Task<bool>>();
    for (var i = 0; i < 20; i++)
    {
        var fromA = i % 2 == 0;
        var index = i;
        tasks.Add(Task.Run(async () =>
        {
            using var client = new HttpClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", fromA ? tokenA : tokenB);
            var url = baseUrls[index % baseUrls.Length];
            var response = await client.PostAsJsonAsync($"{url}/api/transfers",
                new { requestId = Guid.NewGuid(), toUserId = fromA ? b.Id : a.Id, amount = 100m, note = "counter" });
            return response.IsSuccessStatusCode;
        }));
    }
    var results = await Task.WhenAll(tasks);
    var balanceA = await GetBalanceAsync(a.Username);
    var balanceB = await GetBalanceAsync(b.Username);
    var ledgerMatches = await LedgerMatchesAsync(a.Id) && await LedgerMatchesAsync(b.Id);
    var pass = results.All(x => x) && balanceA == 5000m && balanceB == 5000m && ledgerMatches;
    Console.WriteLine($"counter-transfers: {(pass ? "PASS" : "FAIL")} (A={balanceA}, B={balanceB}, ledger={(ledgerMatches ? "ok" : "mismatch")})");
    return pass;
}

async Task<(int Id, string Username)> CreateEmployeeAsync(string username, decimal balance)
{
    var response = await http.PostAsJsonAsync($"{baseUrls[0]}/api/admin/employees",
        new { username, password = "Emp@123", fullName = username, initialBalance = balance });
    response.EnsureSuccessStatusCode();
    var result = await response.Content.ReadFromJsonAsync<CreateEmployeeResult>();
    return (result!.UserId, username);
}

async Task<string> LoginAsync(string baseUrl, string username, string password)
{
    using var client = new HttpClient();
    var response = await client.PostAsJsonAsync($"{baseUrl}/api/auth/login", new { username, password });
    response.EnsureSuccessStatusCode();
    var result = await response.Content.ReadFromJsonAsync<LoginResult>();
    return result!.Token;
}

async Task<decimal> GetBalanceAsync(string username)
{
    using var client = new HttpClient();
    var token = await LoginAsync(baseUrls[0], username, "Emp@123");
    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    var result = await client.GetFromJsonAsync<WalletResult>($"{baseUrls[0]}/api/wallet/me");
    return result!.Balance;
}

async Task<bool> LedgerMatchesAsync(int userId)
{
    await using var connection = new Npgsql.NpgsqlConnection(connectionString);
    await connection.OpenAsync();
    await using var command = new Npgsql.NpgsqlCommand("""
        SELECT w."Balance",
               COALESCE(SUM(CASE WHEN l."Direction" = 'Credit' THEN l."Amount"
                                 WHEN l."Direction" = 'Debit' THEN -l."Amount"
                                 ELSE 0 END), 0)
        FROM "Wallets" w
        LEFT JOIN "LedgerEntries" l ON l."WalletId" = w."Id"
        WHERE w."UserId" = @userId
        GROUP BY w."Id", w."Balance"
        """, connection);
    command.Parameters.AddWithValue("userId", userId);
    await using var reader = await command.ExecuteReaderAsync();
    return await reader.ReadAsync() && reader.GetDecimal(0) == reader.GetDecimal(1);
}

record CreateEmployeeResult(int UserId);
record LoginResult(string Token);
record WalletResult(decimal Balance);
record TransferResult(long TransactionId);
