using EDU.Models.Enums;

namespace EDU.Models;

public class ProjectMembership
{
    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }
    public Project Project { get; set; } = null!;

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public List<Role> Roles { get; set; } = new();

    public DateTime JoinedAt { get; set; }

    public bool HasRole(Role role) => Roles.Contains(role);
}
