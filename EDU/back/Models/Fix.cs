using EDU.Models.ValuesObject;

namespace EDU.Models;

public class Fix
{
    public Guid Id { get; set; }

    public Guid BugId { get; set; }
    public Bug Bug { get; set; } = null!;

    public Guid DeveloperId { get; set; }
    public User Developer { get; set; } = null!;

    public Guid ReleaseId { get; set; }
    public Release Release { get; set; } = null!;

    public DateTime SubmittedAt { get; set; }
    public string? Comment { get; set; }

    public List<ChangeLink> Links { get; set; } = new();

    public FixReview? Review { get; set; }
}
