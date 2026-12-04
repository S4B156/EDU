using EDU.Models.Enums;

namespace EDU.Services.Interfaces;

public interface IAccessPolicy
{
    Task<ProjectOperationStatus> CanViewProjectAsync(Guid projectId, Guid userId);
    Task<ProjectOperationStatus> CanManageProjectAsync(Guid projectId, Guid userId);
    Task<ProjectOperationStatus> CanUnarchiveProjectAsync(Guid projectId, Guid userId);

    Task<ProjectOperationStatus> CanCreateBugAsync(Guid projectId, Guid userId);
    Task<ProjectOperationStatus> CanViewBugAsync(Guid bugId, Guid userId);
    Task<ProjectOperationStatus> CanEditBugAsync(Guid bugId, Guid userId);
    Task<ProjectOperationStatus> CanCommentBugAsync(Guid bugId, Guid userId);
    Task<ProjectOperationStatus> CanEditCommentAsync(Guid commentId, Guid userId);

    Task<ProjectOperationStatus> CanAttachToBugAsync(Guid bugId, Guid userId);
    Task<ProjectOperationStatus> CanDeleteAttachmentAsync(Guid bugId, Guid attachmentId, Guid userId);

    Task<ProjectOperationStatus> CanPlanBugAsync(Guid bugId, Guid userId);
    Task<ProjectOperationStatus> CanTakeBugIntoWorkAsync(Guid bugId, Guid userId);
    Task<ProjectOperationStatus> CanSubmitFixAsync(Guid bugId, Guid userId);
    Task<ProjectOperationStatus> CanReviewFixAsync(Guid bugId, Guid userId);
    Task<ProjectOperationStatus> CanRejectBugAsync(Guid bugId, Guid userId);
    Task<ProjectOperationStatus> CanReopenBugAsync(Guid bugId, Guid userId);
}