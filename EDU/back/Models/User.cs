namespace EDU.Models;

public class User
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public DateTime RegisteredAt { get; set; }

    public ICollection<ProjectMembership> Memberships { get; set; } = new List<ProjectMembership>();
    public ICollection<Bug> AuthoredBugs { get; set; } = new List<Bug>();
    public ICollection<Bug> AssignedBugs { get; set; } = new List<Bug>();
    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    public ICollection<Fix> Fixes { get; set; } = new List<Fix>();
    public ICollection<FixReview> Reviews { get; set; } = new List<FixReview>();
    public ICollection<HistoryEntry> HistoryEntries { get; set; } = new List<HistoryEntry>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Имя не может быть пустым", nameof(name));
        Name = name.Trim();
    }

    public bool VerifyPassword(string raw) => BCrypt.Net.BCrypt.Verify(raw, PasswordHash);
}
