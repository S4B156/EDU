using EDU.Models.Enums;

namespace EDU.Models;

public class FixReview
{
    public Guid Id { get; set; }

    public Guid FixId { get; set; }
    public Fix Fix { get; set; } = null!;

    public Guid ReviewerId { get; set; }
    public User Reviewer { get; set; } = null!;

    public ReviewVerdict Verdict { get; set; }
    public string? Comment { get; set; }
    public DateTime ReviewedAt { get; set; }
}
