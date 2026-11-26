using EDU.Models.Enums;

namespace EDU.Models.Dtos;

public class ProjectMemberResponse
{
    public Guid UserId { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public List<Role> Roles { get; set; } = new();
    public DateTime JoinedAt { get; set; }
}