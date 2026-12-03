using EDU.Models.Enums;

namespace EDU.Models.Dtos;

public record BugSummaryResponse(
    Guid Id,
    int Number,
    string Title,
    Severity Severity,
    Priority Priority,
    BugStatus Status,
    Guid AuthorId,
    Guid? AssigneeId,
    DateOnly? Deadline,
    DateTime CreatedAt,
    DateTime UpdatedAt);