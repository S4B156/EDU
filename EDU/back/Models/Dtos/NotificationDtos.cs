namespace EDU.Models.Dtos;

public class NotificationResponse
{
    public Guid Id { get; set; }
    public Guid? BugId { get; set; }
    public string Message { get; set; } = "";
    public bool Read { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class NotificationListResponse
{
    public int Total { get; set; }
    public List<NotificationResponse> Items { get; set; } = new();
}
