using EDU.Extensions;
using EDU.Models.Dtos;
using EDU.Models.Enums;
using EDU.Services;
using EDU.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EDU.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public class BugsController(IBugsService bugs) : ControllerBase
{
    [HttpPost("projects/{projectId:guid}/bugs")]
    [ProducesResponseType(typeof(BugDetailsResponse), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(Guid projectId, BugDataRequest request)
    {
        var (status, bug) = await bugs.CreateBugAsync(projectId, User.GetUserId(), request);

        return status == ProjectOperationStatus.Success
            ? CreatedAtAction(nameof(GetById), new { id = bug!.Id }, bug)
            : Error(status);
    }

    [HttpGet("projects/{projectId:guid}/bugs")]
    [ProducesResponseType(typeof(List<BugSummaryResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProjectBugs(Guid projectId, [FromQuery] BugFilterRequest filter)
    {
        var (status, items) = await bugs.GetProjectBugsAsync(projectId, User.GetUserId(), filter);
        return status == ProjectOperationStatus.Success ? Ok(items) : Error(status);
    }

    [HttpGet("bugs/{id:guid}")]
    [ProducesResponseType(typeof(BugDetailsResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var (status, bug) = await bugs.GetBugByIdAsync(id, User.GetUserId());
        return status == ProjectOperationStatus.Success ? Ok(bug) : Error(status);
    }

    [HttpPut("bugs/{id:guid}")]
    [ProducesResponseType(typeof(BugDetailsResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(Guid id, BugDataRequest request)
    {
        var (status, bug) = await bugs.UpdateBugAsync(id, User.GetUserId(), request);
        return status == ProjectOperationStatus.Success ? Ok(bug) : Error(status);
    }

    [HttpPost("bugs/{id:guid}/plan")]
    [ProducesResponseType(typeof(BugDetailsResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Plan(Guid id, PlanBugRequest request)
    {
        var (status, bug) = await bugs.PlanBugAsync(id, User.GetUserId(), request);
        return status == ProjectOperationStatus.Success ? Ok(bug) : Error(status);
    }

    [HttpPost("bugs/{id:guid}/take")]
    [ProducesResponseType(typeof(BugDetailsResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> TakeIntoWork(Guid id)
    {
        var (status, bug) = await bugs.TakeIntoWorkAsync(id, User.GetUserId());
        return status == ProjectOperationStatus.Success ? Ok(bug) : Error(status);
    }

    [HttpPost("bugs/{id:guid}/fixes")]
    [ProducesResponseType(typeof(BugDetailsResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> SubmitFix(Guid id, SubmitFixRequest request)
    {
        var (status, bug) = await bugs.SubmitFixAsync(id, User.GetUserId(), request);
        return status == ProjectOperationStatus.Success ? Ok(bug) : Error(status);
    }

    [HttpPost("bugs/{id:guid}/review")]
    [ProducesResponseType(typeof(BugDetailsResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> ReviewFix(Guid id, ReviewFixRequest request)
    {
        var (status, bug) = await bugs.ReviewFixAsync(id, User.GetUserId(), request);
        return status == ProjectOperationStatus.Success ? Ok(bug) : Error(status);
    }

    [HttpPost("bugs/{id:guid}/reject")]
    [ProducesResponseType(typeof(BugDetailsResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Reject(Guid id, ReasonRequest request)
    {
        var (status, bug) = await bugs.RejectBugAsync(id, User.GetUserId(), request);
        return status == ProjectOperationStatus.Success ? Ok(bug) : Error(status);
    }

    [HttpPost("bugs/{id:guid}/reopen")]
    [ProducesResponseType(typeof(BugDetailsResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Reopen(Guid id, ReasonRequest request)
    {
        var (status, bug) = await bugs.ReopenBugAsync(id, User.GetUserId(), request);
        return status == ProjectOperationStatus.Success ? Ok(bug) : Error(status);
    }

    [HttpPost("bugs/{id:guid}/comments")]
    [ProducesResponseType(typeof(CommentResponse), StatusCodes.Status201Created)]
    public async Task<IActionResult> AddComment(Guid id, CommentRequest request)
    {
        var (status, comment) = await bugs.AddCommentAsync(id, User.GetUserId(), request);
        return status == ProjectOperationStatus.Success
            ? StatusCode(StatusCodes.Status201Created, comment)
            : Error(status);
    }

    [HttpPut("bugs/{id:guid}/comments/{commentId:guid}")]
    [ProducesResponseType(typeof(CommentResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> EditComment(Guid id, Guid commentId, CommentRequest request)
    {
        var (status, comment) = await bugs.EditCommentAsync(id, commentId, User.GetUserId(), request);
        return status == ProjectOperationStatus.Success ? Ok(comment) : Error(status);
    }

    [HttpGet("bugs/{id:guid}/history")]
    [ProducesResponseType(typeof(List<BugHistoryResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetHistory(Guid id)
    {
        var (status, history) = await bugs.GetHistoryAsync(id, User.GetUserId());
        return status == ProjectOperationStatus.Success ? Ok(history) : Error(status);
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
            BadRequest(new { error = "Операция недопустима для текущего состояния бага или данных" }),
        _ => StatusCode(StatusCodes.Status500InternalServerError)
    };
}