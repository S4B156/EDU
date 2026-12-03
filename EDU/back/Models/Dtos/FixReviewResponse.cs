using EDU.Models.Enums;

namespace EDU.Models.Dtos;

public record FixReviewResponse(
    ReviewVerdict Verdict,
    string? Comment,
    Guid ReviewerId,
    DateTime ReviewedAt);