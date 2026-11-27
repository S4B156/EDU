using EDU.Models.Enums;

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

    public void Update(string name, string description, string? repositoryUrl)
    {
        Name = name.Trim();
        Description = description.Trim();
        RepositoryUrl = string.IsNullOrWhiteSpace(repositoryUrl) ? null : repositoryUrl.Trim();
    }

    public void Archive() => Archived = true;

    public void Unarchive() => Archived = false;

    public ProjectMembership AddMember(User user, IEnumerable<Role> roles)
    {
        var membership = new ProjectMembership
        {
            Id = Guid.NewGuid(),
            ProjectId = Id,
            Project = this,
            UserId = user.Id,
            User = user,
            Roles = roles.Distinct().ToList(),
            JoinedAt = DateTime.UtcNow
        };
        Members.Add(membership);
        return membership;
    }

    public void ChangeRoles(Guid userId, IEnumerable<Role> roles)
    {
        var membership = Members.FirstOrDefault(m => m.UserId == userId)
            ?? throw new InvalidOperationException("Пользователь не участвует в ПО");
        membership.Roles = roles.Distinct().ToList();
    }

    public void RemoveMember(Guid userId)
    {
        var membership = Members.FirstOrDefault(m => m.UserId == userId);
        if (membership != null)
            Members.Remove(membership);
    }

    public bool IsMember(Guid userId) => Members.Any(m => m.UserId == userId);

    public bool HasRole(Guid userId, Role role) =>
        Members.Any(m => m.UserId == userId && m.Roles.Contains(role));

    public int CountMembersWithRole(Role role) => Members.Count(m => m.Roles.Contains(role));

    public Release AddRelease(string version, string? description, DateOnly? releaseDate)
    {
        var release = new Release
        {
            Id = Guid.NewGuid(),
            ProjectId = Id,
            Project = this,
            Version = version.Trim(),
            Description = description?.Trim() ?? "",
            ReleaseDate = releaseDate
        };
        Releases.Add(release);
        return release;
    }

    public Release? FindRelease(Guid releaseId) => Releases.FirstOrDefault(r => r.Id == releaseId);

    public int NextBugNumber() => ++LastBugNumber;
}
