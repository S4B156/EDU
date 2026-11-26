using EDU.Models.Enums;

namespace EDU.Models.Dtos;

public class ProjectSummaryResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string? RepositoryUrl { get; set; }
    public bool Archived { get; set; }
    public DateTime CreatedAt { get; set; }
    public int MembersCount { get; set; }
    public int BugsCount { get; set; }
    public List<Role> MyRoles { get; set; } = new();
}