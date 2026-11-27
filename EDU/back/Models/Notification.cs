namespace EDU.Models;

public class Notification
{
    public Guid Id { get; set; }

    public Guid RecipientId { get; set; }
    public User Recipient { get; set; } = null!;

    public Guid? BugId { get; set; }
    public Bug? Bug { get; set; }

    public string Message { get; set; } = null!;
    public bool Read { get; set; }
    public DateTime CreatedAt { get; set; }

    public void MarkAsRead() => Read = true;
}
