namespace EDU.Models;

public class Release
{
    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }
    public Project Project { get; set; } = null!;

    public string Version { get; set; } = null!;
    public string Description { get; set; } = null!;
    public DateOnly? ReleaseDate { get; set; }

    public ICollection<Bug> FoundBugs { get; set; } = new List<Bug>();

    public ICollection<Bug> TargetedBugs { get; set; } = new List<Bug>();

    public ICollection<Fix> Fixes { get; set; } = new List<Fix>();
}
