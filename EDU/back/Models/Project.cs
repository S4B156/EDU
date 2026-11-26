namespace EDU.Models;

public class Project
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public string Description { get; set; } = null!;
    public string? RepositoryUrl { get; set; }
    public bool Archived { get; set; }
    public DateTime CreatedAt { get; set; }

    public int LastBugNumber { get; set; }

    public ICollection<ProjectMembership> Members { get; set; } = new List<ProjectMembership>();

    public ICollection<Release> Releases { get; set; } = new List<Release>();

    public ICollection<Bug> Bugs { get; set; } = new List<Bug>();
}
