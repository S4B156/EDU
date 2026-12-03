using EDU.Models.Enums;

namespace EDU.Models.Dtos;

public record BugDetailsResponse(
    Guid Id,
    Guid ProjectId,
    int Number,
    string Title,
    string Description,
    string StepsToReproduce,
    string ExpectedResult,
    string ActualResult,
    string Environment,
    Severity Severity,
    Priority Priority,
    BugStatus Status,
    string? Justification,
    DateOnly? Deadline,
    Guid FoundInReleaseId,
    Guid? TargetReleaseId,
    Guid? FixedInReleaseId,
    Guid AuthorId,
    Guid? AssigneeId,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    List<CommentResponse> Comments,
    List<FixResponse> Fixes);