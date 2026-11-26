namespace EDU.Models;

public class Comment
{
    public Guid Id { get; set; }

    public Guid BugId { get; set; }
    public Bug Bug { get; set; } = null!;

    public Guid AuthorId { get; set; }
    public User Author { get; set; } = null!;

    public string Text { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime? EditedAt { get; set; }
}
