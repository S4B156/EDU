using EDU.Models.Dtos;
using EDU.Models.Enums;

namespace EDU.Services;

public interface IBugsService
{
    Task<(ProjectOperationStatus Status, BugDetailsResponse? Bug)> CreateBugAsync(
        Guid projectId, Guid authorId, BugDataRequest request);

    Task<(ProjectOperationStatus Status, List<BugSummaryResponse>? Bugs)> GetProjectBugsAsync(
        Guid projectId, Guid userId, BugFilterRequest filter);

    Task<(ProjectOperationStatus Status, BugDetailsResponse? Bug)> GetBugByIdAsync(
        Guid bugId, Guid userId);

    Task<(ProjectOperationStatus Status, BugDetailsResponse? Bug)> UpdateBugAsync(
        Guid bugId, Guid actorId, BugDataRequest request);

    Task<(ProjectOperationStatus Status, BugDetailsResponse? Bug)> PlanBugAsync(
        Guid bugId, Guid actorId, PlanBugRequest request);

    Task<(ProjectOperationStatus Status, BugDetailsResponse? Bug)> TakeIntoWorkAsync(
        Guid bugId, Guid actorId);

    Task<(ProjectOperationStatus Status, BugDetailsResponse? Bug)> SubmitFixAsync(
        Guid bugId, Guid actorId, SubmitFixRequest request);

    Task<(ProjectOperationStatus Status, BugDetailsResponse? Bug)> ReviewFixAsync(
        Guid bugId, Guid actorId, ReviewFixRequest request);

    Task<(ProjectOperationStatus Status, BugDetailsResponse? Bug)> RejectBugAsync(
        Guid bugId, Guid actorId, ReasonRequest request);

    Task<(ProjectOperationStatus Status, BugDetailsResponse? Bug)> ReopenBugAsync(
        Guid bugId, Guid actorId, ReasonRequest request);

    Task<(ProjectOperationStatus Status, CommentResponse? Comment)> AddCommentAsync(
        Guid bugId, Guid actorId, CommentRequest request);

    Task<(ProjectOperationStatus Status, CommentResponse? Comment)> EditCommentAsync(
        Guid bugId, Guid commentId, Guid actorId, CommentRequest request);

    Task<(ProjectOperationStatus Status, List<BugHistoryResponse>? History)> GetHistoryAsync(
        Guid bugId, Guid userId);
}
