namespace EDU.Models.Dtos;

public class ProjectDetailsResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string? RepositoryUrl { get; set; }
    public bool Archived { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<ProjectMemberResponse> Members { get; set; } = new();
    public List<ReleaseResponse> Releases { get; set; } = new();
}