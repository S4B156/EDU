using EDU.Extensions;
using EDU.Models.Dtos;
using EDU.Models.Enums;
using EDU.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EDU.Controllers;

[ApiController]
[Authorize]
[Route("api/projects")]
public class ProjectsController(IProjects projects) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ProjectDetailsResponse), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateProjectRequest request)
    {
        var (status, project) = await projects.CreateProjectAsync(User.GetUserId(), request);

        return status == ProjectOperationStatus.Success
            ? CreatedAtAction(nameof(GetById), new { id = project!.Id }, project)
            : Error(status);
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<ProjectSummaryResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMine([FromQuery] bool includeArchived = false) =>
        Ok(await projects.GetUserProjectsAsync(User.GetUserId(), includeArchived));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ProjectDetailsResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var (status, project) = await projects.GetProjectByIdAsync(id, User.GetUserId());
        return status == ProjectOperationStatus.Success ? Ok(project) : Error(status);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ProjectDetailsResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(Guid id, UpdateProjectRequest request)
    {
        var (status, project) = await projects.UpdateProjectAsync(id, User.GetUserId(), request);
        return status == ProjectOperationStatus.Success ? Ok(project) : Error(status);
    }

    [HttpPost("{id:guid}/archive")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Archive(Guid id)
    {
        var status = await projects.ArchiveProjectAsync(id, User.GetUserId());
        return status == ProjectOperationStatus.Success ? NoContent() : Error(status);
    }

    [HttpPost("{id:guid}/unarchive")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Unarchive(Guid id)
    {
        var status = await projects.UnarchiveProjectAsync(id, User.GetUserId());
        return status == ProjectOperationStatus.Success ? NoContent() : Error(status);
    }

    [HttpPost("{id:guid}/members")]
    [ProducesResponseType(typeof(ProjectMemberResponse), StatusCodes.Status201Created)]
    public async Task<IActionResult> AddMember(Guid id, AddProjectMemberRequest request)
    {
        var (status, member) = await projects.AddMemberAsync(id, User.GetUserId(), request);
        return status == ProjectOperationStatus.Success
            ? StatusCode(StatusCodes.Status201Created, member)
            : Error(status);
    }

    [HttpPut("{id:guid}/members/{userId:guid}/roles")]
    [ProducesResponseType(typeof(ProjectMemberResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> ChangeMemberRoles(Guid id, Guid userId, ChangeMemberRolesRequest request)
    {
        var (status, member) = await projects.ChangeMemberRolesAsync(id, User.GetUserId(), userId, request);
        return status == ProjectOperationStatus.Success ? Ok(member) : Error(status);
    }

    [HttpDelete("{id:guid}/members/{userId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveMember(Guid id, Guid userId)
    {
        var status = await projects.RemoveMemberAsync(id, User.GetUserId(), userId);
        return status == ProjectOperationStatus.Success ? NoContent() : Error(status);
    }

    [HttpGet("{id:guid}/releases")]
    [ProducesResponseType(typeof(List<ReleaseResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetReleases(Guid id)
    {
        var (status, releases) = await projects.GetReleasesAsync(id, User.GetUserId());
        return status == ProjectOperationStatus.Success ? Ok(releases) : Error(status);
    }

    [HttpPost("{id:guid}/releases")]
    [ProducesResponseType(typeof(ReleaseResponse), StatusCodes.Status201Created)]
    public async Task<IActionResult> AddRelease(Guid id, CreateReleaseRequest request)
    {
        var (status, release) = await projects.AddReleaseAsync(id, User.GetUserId(), request);
        return status == ProjectOperationStatus.Success
            ? StatusCode(StatusCodes.Status201Created, release)
            : Error(status);
    }

    private IActionResult Error(ProjectOperationStatus status) => status switch
    {
        ProjectOperationStatus.NotFound =>
            NotFound(new { error = "Не найдено" }),
        ProjectOperationStatus.Forbidden =>
            StatusCode(StatusCodes.Status403Forbidden,
                new { error = "Недостаточно прав для этой операции в данном ПО" }),
        ProjectOperationStatus.AlreadyExists =>
            Conflict(new { error = "Такая запись уже существует" }),
        ProjectOperationStatus.ProjectArchived =>
            Conflict(new { error = "ПО находится в архиве" }),
        ProjectOperationStatus.InvalidOperation =>
            BadRequest(new { error = "Операция недопустима (например, нельзя убрать последнего менеджера)" }),
        _ => StatusCode(StatusCodes.Status500InternalServerError)
    };
}
