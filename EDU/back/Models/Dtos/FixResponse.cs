namespace EDU.Models.Dtos;

public record FixResponse(
    Guid Id,
    Guid DeveloperId,
    Guid ReleaseId,
    DateTime SubmittedAt,
    string? Comment,
    List<ChangeLinkResponse> Links,
    FixReviewResponse? Review);