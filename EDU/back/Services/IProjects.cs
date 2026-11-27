using EDU.Models.Dtos;

namespace EDU.Services;

public enum ProjectOperationStatus
{
    Success,
    NotFound,
    Forbidden,
    AlreadyExists,
    ProjectArchived,
    InvalidOperation
}

public interface IProjects
{
    Task<(ProjectOperationStatus Status, ProjectDetailsResponse? Project)> CreateProjectAsync(
        Guid creatorId, CreateProjectRequest request);

    Task<List<ProjectSummaryResponse>> GetUserProjectsAsync(Guid userId, bool includeArchived = false);

    Task<(ProjectOperationStatus Status, ProjectDetailsResponse? Project)> GetProjectByIdAsync(
        Guid projectId, Guid userId);

    Task<(ProjectOperationStatus Status, ProjectDetailsResponse? Project)> UpdateProjectAsync(
        Guid projectId, Guid actorId, UpdateProjectRequest request);

    Task<ProjectOperationStatus> ArchiveProjectAsync(Guid projectId, Guid actorId);

    Task<ProjectOperationStatus> UnarchiveProjectAsync(Guid projectId, Guid actorId);

    Task<(ProjectOperationStatus Status, ProjectMemberResponse? Member)> AddMemberAsync(
        Guid projectId, Guid actorId, AddProjectMemberRequest request);

    Task<(ProjectOperationStatus Status, ProjectMemberResponse? Member)> ChangeMemberRolesAsync(
        Guid projectId, Guid actorId, Guid targetUserId, ChangeMemberRolesRequest request);

    Task<ProjectOperationStatus> RemoveMemberAsync(Guid projectId, Guid actorId, Guid targetUserId);

    Task<(ProjectOperationStatus Status, ReleaseResponse? Release)> AddReleaseAsync(
        Guid projectId, Guid actorId, CreateReleaseRequest request);

    Task<(ProjectOperationStatus Status, List<ReleaseResponse>? Releases)> GetReleasesAsync(
        Guid projectId, Guid userId);
}
