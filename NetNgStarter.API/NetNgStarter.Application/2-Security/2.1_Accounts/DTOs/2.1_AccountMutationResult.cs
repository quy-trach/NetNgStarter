namespace NetNgStarter.Application.Security.Accounts.DTOs;

public enum AccountMutationStatus
{
    Created,
    Success,
    NotFound,
    Conflict,
    InvalidRoles,
    Invalid
}

public sealed record AccountMutationResult(
    AccountMutationStatus Status,
    AccountSummaryDto? Account = null,
    string? Error = null);
