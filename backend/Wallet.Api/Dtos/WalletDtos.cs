namespace Wallet.Api.Dtos;

public record TransferRequest(Guid RequestId, int ToUserId, decimal Amount, string? Note);
public record TopUpRequest(Guid RequestId, decimal Amount, string? Note);
public record CreateEmployeeRequest(string Username, string Password, string FullName, decimal InitialBalance);
public record StatusRequest(string Status);
