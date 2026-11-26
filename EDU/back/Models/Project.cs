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

    public void Update(string name, string description, string? repoUrl)
    {
        Name = name.Trim();
        Description = description.Trim();
        RepositoryUrl = string.IsNullOrWhiteSpace(repoUrl) ? null : repoUrl.Trim();
    }

    public void Archive() => Archived = true;

    public void Unarchive() => Archived = false;

    public ProjectMembership AddMember(User user, IEnumerable<Role> roles)
    {
        var distinctRoles = roles.Distinct().ToList();
        if (distinctRoles.Count == 0)
            throw new ArgumentException("Участнику должна быть назначена хотя бы одна роль.", nameof(roles));

        if (IsMember(user.Id))
            throw new InvalidOperationException("Пользователь уже является участником ПО.");

        var membership = new ProjectMembership
        {
            Id = Guid.NewGuid(),
            ProjectId = Id,
            Project = this,
            UserId = user.Id,
            User = user,
            Roles = distinctRoles,
            JoinedAt = DateTime.UtcNow
        };

        Members.Add(membership);
        return membership;
    }

    public void ChangeRoles(Guid userId, IEnumerable<Role> roles)
    {
        var distinctRoles = roles.Distinct().ToList();
        if (distinctRoles.Count == 0)
            throw new ArgumentException("Участнику должна быть назначена хотя бы одна роль.", nameof(roles));

        var membership = Members.FirstOrDefault(m => m.UserId == userId)
            ?? throw new KeyNotFoundException("Участник не найден в данном ПО.");

        membership.Roles = distinctRoles;
    }

    public void RemoveMember(Guid userId)
    {
        var membership = Members.FirstOrDefault(m => m.UserId == userId)
            ?? throw new KeyNotFoundException("Участник не найден в данном ПО.");

        Members.Remove(membership);
    }

    public bool IsMember(Guid userId) => Members.Any(m => m.UserId == userId);

    public bool HasRole(Guid userId, Role role) =>
        Members.Any(m => m.UserId == userId && m.HasRole(role));

    public int CountMembersWithRole(Role role) =>
        Members.Count(m => m.HasRole(role));

    public Release AddRelease(string version, string description, DateOnly? date)
    {
        var trimmedVersion = version.Trim();
        if (Releases.Any(r => r.Version.Equals(trimmedVersion, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Релиз с версией '{trimmedVersion}' уже существует в данном ПО.");

        var release = new Release
        {
            Id = Guid.NewGuid(),
            ProjectId = Id,
            Project = this,
            Version = trimmedVersion,
            Description = description.Trim(),
            ReleaseDate = date
        };

        Releases.Add(release);
        return release;
    }

    public Release? FindRelease(Guid releaseId) =>
        Releases.FirstOrDefault(r => r.Id == releaseId);

    public int NextBugNumber() => ++LastBugNumber;
}