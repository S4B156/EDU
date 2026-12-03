namespace EDU.Models.Dtos;

public record BugHistoryResponse(
    Guid Id,
    Guid UserId,
    string Field,
    string? OldValue,
    string? NewValue,
    DateTime CreatedAt);