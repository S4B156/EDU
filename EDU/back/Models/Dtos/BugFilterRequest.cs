using EDU.Models.Enums;

namespace EDU.Models.Dtos;

public record BugFilterRequest(
    BugStatus? Status = null,
    Severity? Severity = null,
    Priority? Priority = null,
    Guid? AuthorId = null,
    Guid? AssigneeId = null,
    Guid? ReleaseId = null,
    string? Search = null);