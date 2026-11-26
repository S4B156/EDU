namespace EDU.Models;

public class HistoryEntry
{
    public Guid Id { get; set; }

    public Guid BugId { get; set; }
    public Bug Bug { get; set; } = null!;

    public Guid InitiatorId { get; set; }
    public User Initiator { get; set; } = null!;

    public string Field { get; set; } = null!;
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public DateTime CreatedAt { get; set; }
}
