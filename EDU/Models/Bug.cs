using EDU.Models.Enums;

namespace EDU.Models;

public class Bug
{
    public Guid Id { get; set; }
    public int Number { get; set; }
    public string Title { get; set; } = null!;
    public string Description { get; set; } = null!;
    public string StepsToReproduce { get; set; } = null!;
    public string ExpectedResult { get; set; } = null!;
    public string ActualResult { get; set; } = null!;
    public string Environment { get; set; } = null!;

    public Severity Severity { get; set; }
    public Priority Priority { get; set; }
    public BugStatus Status { get; set; } = BugStatus.New;

    public string? Justification { get; set; }
    public DateOnly? Deadline { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Guid ProjectId { get; set; }
    public Project Project { get; set; } = null!;

    public Guid AuthorId { get; set; }
    public User Author { get; set; } = null!;

    public Guid? AssigneeId { get; set; }
    public User? Assignee { get; set; }

    public Guid FoundInReleaseId { get; set; }
    public Release FoundInRelease { get; set; } = null!;

    public Guid? TargetReleaseId { get; set; }
    public Release? TargetRelease { get; set; }

    public ICollection<Attachment> Attachments { get; set; } = new List<Attachment>();
    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    public ICollection<Fix> Fixes { get; set; } = new List<Fix>();
    public ICollection<HistoryEntry> History { get; set; } = new List<HistoryEntry>();

    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}
