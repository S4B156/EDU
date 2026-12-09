using EDU.Data;
using EDU.Models;
using EDU.Models.Dtos;
using EDU.Models.Enums;
using EDU.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EDU.Services;

public class ProjectsService(AppDbContext db, IAccessPolicy policy) : IProjects
{
    public async Task<(ProjectOperationStatus Status, ProjectDetailsResponse? Project)> CreateProjectAsync(
        Guid creatorId, CreateProjectRequest request)
    {
        var creator = await db.Users.FindAsync(creatorId);
        if (creator == null)
            return (ProjectOperationStatus.NotFound, null);

        var name = request.Name!.Trim();
        if (await db.Projects.AnyAsync(p => p.Name == name))
            return (ProjectOperationStatus.AlreadyExists, null);

        var project = new Project
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = request.Description!.Trim(),
            RepositoryUrl = string.IsNullOrWhiteSpace(request.RepositoryUrl)
                ? null
                : request.RepositoryUrl.Trim(),
            Archived = false,
            CreatedAt = DateTime.UtcNow,
            LastBugNumber = 0
        };

        project.AddMember(creator, [Role.Manager]);

        db.Projects.Add(project);
        await db.SaveChangesAsync();

        return (ProjectOperationStatus.Success, MapToDetails(project));
    }

    public async Task<List<ProjectSummaryResponse>> GetUserProjectsAsync(Guid userId, bool includeArchived = false)
    {
        var query = db.Projects
            .AsNoTracking()
            .Where(p => p.Members.Any(m => m.UserId == userId));

        if (!includeArchived)
            query = query.Where(p => !p.Archived);

        return await query
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new ProjectSummaryResponse
            {
                Id = p.Id,
                Name = p.Name,
                Description = p.Description,
                RepositoryUrl = p.RepositoryUrl,
                Archived = p.Archived,
                CreatedAt = p.CreatedAt,
                MembersCount = p.Members.Count,
                BugsCount = p.Bugs.Count,
                MyRoles = p.Members
                    .Where(m => m.UserId == userId)
                    .Select(m => m.Roles)
                    .FirstOrDefault() ?? new List<Role>()
            })
            .ToListAsync();
    }

    public async Task<(ProjectOperationStatus Status, ProjectDetailsResponse? Project)> GetProjectByIdAsync(
        Guid projectId, Guid userId)
    {
        var access = await policy.CanViewProjectAsync(projectId, userId);
        if (access != ProjectOperationStatus.Success)
            return (access, null);

        var project = await LoadProjectGraphAsync(projectId, asNoTracking: true);
        if (project == null)
            return (ProjectOperationStatus.NotFound, null);

        return (ProjectOperationStatus.Success, MapToDetails(project));
    }

    public async Task<(ProjectOperationStatus Status, ProjectDetailsResponse? Project)> UpdateProjectAsync(
        Guid projectId, Guid actorId, UpdateProjectRequest request)
    {
        var access = await policy.CanManageProjectAsync(projectId, actorId);
        if (access != ProjectOperationStatus.Success)
            return (access, null);

        var project = await LoadProjectGraphAsync(projectId);
        if (project == null)
            return (ProjectOperationStatus.NotFound, null);

        var newName = request.Name!.Trim();
        if (!string.Equals(project.Name, newName, StringComparison.Ordinal) &&
            await db.Projects.AnyAsync(p => p.Id != projectId && p.Name == newName))
        {
            return (ProjectOperationStatus.AlreadyExists, null);
        }

        project.Update(newName, request.Description!, request.RepositoryUrl);
        await db.SaveChangesAsync();

        return (ProjectOperationStatus.Success, MapToDetails(project));
    }

    public async Task<ProjectOperationStatus> ArchiveProjectAsync(Guid projectId, Guid actorId)
    {
        var access = await policy.CanManageProjectAsync(projectId, actorId);
        if (access != ProjectOperationStatus.Success)
            return access;

        var project = await db.Projects.FirstOrDefaultAsync(p => p.Id == projectId);
        if (project == null)
            return ProjectOperationStatus.NotFound;

        project.Archive();
        await db.SaveChangesAsync();

        return ProjectOperationStatus.Success;
    }

    public async Task<ProjectOperationStatus> UnarchiveProjectAsync(Guid projectId, Guid actorId)
    {
        var access = await policy.CanUnarchiveProjectAsync(projectId, actorId);
        if (access != ProjectOperationStatus.Success)
            return access;

        var project = await db.Projects.FirstOrDefaultAsync(p => p.Id == projectId);
        if (project == null)
            return ProjectOperationStatus.NotFound;

        project.Unarchive();
        await db.SaveChangesAsync();

        return ProjectOperationStatus.Success;
    }

    public async Task<(ProjectOperationStatus Status, ProjectMemberResponse? Member)> AddMemberAsync(
        Guid projectId, Guid actorId, AddProjectMemberRequest request)
    {
        var distinctRoles = request.Roles.Distinct().ToList();
        if (distinctRoles.Count == 0)
            return (ProjectOperationStatus.InvalidOperation, null);

        var access = await policy.CanManageProjectAsync(projectId, actorId);
        if (access != ProjectOperationStatus.Success)
            return (access, null);

        var project = await db.Projects
            .Include(p => p.Members)
                .ThenInclude(m => m.User)
            .FirstOrDefaultAsync(p => p.Id == projectId);

        if (project == null)
            return (ProjectOperationStatus.NotFound, null);

        if (project.IsMember(request.UserId))
            return (ProjectOperationStatus.AlreadyExists, null);

        var user = await db.Users.FindAsync(request.UserId);
        if (user == null)
            return (ProjectOperationStatus.NotFound, null);

        var membership = project.AddMember(user, distinctRoles);
        db.ProjectMemberships.Add(membership);
        await db.SaveChangesAsync();

        return (ProjectOperationStatus.Success, MapToMemberResponse(membership));
    }

    public async Task<(ProjectOperationStatus Status, ProjectMemberResponse? Member)> ChangeMemberRolesAsync(
        Guid projectId, Guid actorId, Guid targetUserId, ChangeMemberRolesRequest request)
    {
        var distinctRoles = request.Roles.Distinct().ToList();
        if (distinctRoles.Count == 0)
            return (ProjectOperationStatus.InvalidOperation, null);

        var access = await policy.CanManageProjectAsync(projectId, actorId);
        if (access != ProjectOperationStatus.Success)
            return (access, null);

        var project = await db.Projects
            .Include(p => p.Members)
                .ThenInclude(m => m.User)
            .FirstOrDefaultAsync(p => p.Id == projectId);

        if (project == null)
            return (ProjectOperationStatus.NotFound, null);

        var membership = project.Members.FirstOrDefault(m => m.UserId == targetUserId);
        if (membership == null)
            return (ProjectOperationStatus.NotFound, null);

        var wasManager = membership.HasRole(Role.Manager);
        var willBeManager = distinctRoles.Contains(Role.Manager);
        if (wasManager && !willBeManager && project.CountMembersWithRole(Role.Manager) <= 1)
            return (ProjectOperationStatus.InvalidOperation, null);

        project.ChangeRoles(targetUserId, distinctRoles);
        await db.SaveChangesAsync();

        return (ProjectOperationStatus.Success, MapToMemberResponse(membership));
    }

    public async Task<ProjectOperationStatus> RemoveMemberAsync(Guid projectId, Guid actorId, Guid targetUserId)
    {
        var access = await policy.CanManageProjectAsync(projectId, actorId);
        if (access != ProjectOperationStatus.Success)
            return access;

        var project = await db.Projects
            .Include(p => p.Members)
            .FirstOrDefaultAsync(p => p.Id == projectId);

        if (project == null)
            return ProjectOperationStatus.NotFound;

        var membership = project.Members.FirstOrDefault(m => m.UserId == targetUserId);
        if (membership == null)
            return ProjectOperationStatus.NotFound;

        if (membership.HasRole(Role.Manager) && project.CountMembersWithRole(Role.Manager) <= 1)
            return ProjectOperationStatus.InvalidOperation;

        project.RemoveMember(targetUserId);
        await db.SaveChangesAsync();

        return ProjectOperationStatus.Success;
    }

    public async Task<(ProjectOperationStatus Status, ReleaseResponse? Release)> AddReleaseAsync(
        Guid projectId, Guid actorId, CreateReleaseRequest request)
    {
        var access = await policy.CanManageProjectAsync(projectId, actorId);
        if (access != ProjectOperationStatus.Success)
            return (access, null);

        var project = await db.Projects
            .Include(p => p.Releases)
            .FirstOrDefaultAsync(p => p.Id == projectId);

        if (project == null)
            return (ProjectOperationStatus.NotFound, null);

        var version = request.Version!.Trim();
        if (project.Releases.Any(r => r.Version.Equals(version, StringComparison.OrdinalIgnoreCase)))
            return (ProjectOperationStatus.AlreadyExists, null);

        var release = project.AddRelease(version, request.Description!, request.ReleaseDate);
        db.Releases.Add(release);
        await db.SaveChangesAsync();

        return (ProjectOperationStatus.Success, MapToReleaseResponse(release));
    }

    public async Task<(ProjectOperationStatus Status, List<ReleaseResponse>? Releases)> GetReleasesAsync(
        Guid projectId, Guid userId)
    {
        var access = await policy.CanViewProjectAsync(projectId, userId);
        if (access != ProjectOperationStatus.Success)
            return (access, null);

        var project = await db.Projects
            .AsNoTracking()
            .Include(p => p.Releases)
            .FirstOrDefaultAsync(p => p.Id == projectId);

        if (project == null)
            return (ProjectOperationStatus.NotFound, null);

        var releases = project.Releases
            .OrderByDescending(r => r.ReleaseDate)
            .ThenBy(r => r.Version)
            .Select(MapToReleaseResponse)
            .ToList();

        return (ProjectOperationStatus.Success, releases);
    }

    private async Task<Project?> LoadProjectGraphAsync(Guid projectId, bool asNoTracking = false)
    {
        IQueryable<Project> query = db.Projects
            .Include(p => p.Members)
                .ThenInclude(m => m.User)
            .Include(p => p.Releases);

        if (asNoTracking)
            query = query.AsNoTracking();

        return await query.FirstOrDefaultAsync(p => p.Id == projectId);
    }

    private static ProjectDetailsResponse MapToDetails(Project project) => new()
    {
        Id = project.Id,
        Name = project.Name,
        Description = project.Description,
        RepositoryUrl = project.RepositoryUrl,
        Archived = project.Archived,
        CreatedAt = project.CreatedAt,
        Members = project.Members
            .OrderBy(m => m.JoinedAt)
            .Select(MapToMemberResponse)
            .ToList(),
        Releases = project.Releases
            .OrderByDescending(r => r.ReleaseDate)
            .ThenBy(r => r.Version)
            .Select(MapToReleaseResponse)
            .ToList()
    };

    private static ProjectMemberResponse MapToMemberResponse(ProjectMembership m) => new()
    {
        UserId = m.UserId,
        Name = m.User?.Name ?? "",
        Email = m.User?.Email ?? "",
        Roles = m.Roles,
        JoinedAt = m.JoinedAt
    };

    private static ReleaseResponse MapToReleaseResponse(Release r) => new()
    {
        Id = r.Id,
        Version = r.Version,
        Description = r.Description,
        ReleaseDate = r.ReleaseDate
    };
}