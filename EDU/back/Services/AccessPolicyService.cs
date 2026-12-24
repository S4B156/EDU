using EDU.Data;
using EDU.Models;
using EDU.Models.Enums;
using EDU.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EDU.Services;

public class AccessPolicyService(AppDbContext db) : IAccessPolicy
{
    public async Task<ProjectOperationStatus> CanViewProjectAsync(Guid projectId, Guid userId)
    {
        var project = await LoadProjectAsync(projectId);
        if (project == null)
            return ProjectOperationStatus.NotFound;

        return project.IsMember(userId)
            ? ProjectOperationStatus.Success
            : ProjectOperationStatus.Forbidden;
    }

    public async Task<ProjectOperationStatus> CanManageProjectAsync(Guid projectId, Guid userId)
    {
        var project = await LoadProjectAsync(projectId);
        if (project == null)
            return ProjectOperationStatus.NotFound;

        if (!project.HasRole(userId, Role.Manager))
            return ProjectOperationStatus.Forbidden;

        return project.Archived
            ? ProjectOperationStatus.ProjectArchived
            : ProjectOperationStatus.Success;
    }

    public async Task<ProjectOperationStatus> CanUnarchiveProjectAsync(Guid projectId, Guid userId)
    {
        var project = await LoadProjectAsync(projectId);
        if (project == null)
            return ProjectOperationStatus.NotFound;

        if (!project.HasRole(userId, Role.Manager))
            return ProjectOperationStatus.Forbidden;

        return project.Archived
            ? ProjectOperationStatus.Success
            : ProjectOperationStatus.InvalidOperation;
    }

    public async Task<ProjectOperationStatus> CanCreateBugAsync(Guid projectId, Guid userId)
    {
        var project = await LoadProjectAsync(projectId);
        if (project == null)
            return ProjectOperationStatus.NotFound;

        if (!project.IsMember(userId))
            return ProjectOperationStatus.Forbidden;

        return project.Archived
            ? ProjectOperationStatus.ProjectArchived
            : ProjectOperationStatus.Success;
    }

    public async Task<ProjectOperationStatus> CanViewBugAsync(Guid bugId, Guid userId)
    {
        var context = await LoadBugContextAsync(bugId);
        if (context == null)
            return ProjectOperationStatus.NotFound;

        return context.Project.IsMember(userId)
            ? ProjectOperationStatus.Success
            : ProjectOperationStatus.Forbidden;
    }

    public async Task<ProjectOperationStatus> CanEditBugAsync(Guid bugId, Guid userId)
    {
        var context = await LoadBugContextAsync(bugId);
        if (context == null)
            return ProjectOperationStatus.NotFound;

        return CheckMemberInActiveProject(context.Project, userId);
    }

    public async Task<ProjectOperationStatus> CanCommentBugAsync(Guid bugId, Guid userId)
    {
        var context = await LoadBugContextAsync(bugId);
        if (context == null)
            return ProjectOperationStatus.NotFound;

        return CheckMemberInActiveProject(context.Project, userId);
    }

    public async Task<ProjectOperationStatus> CanEditCommentAsync(Guid commentId, Guid userId)
    {
        var comment = await db.Comments
            .AsNoTracking()
            .Where(c => c.Id == commentId)
            .Select(c => new { c.AuthorId, c.Bug.ProjectId })
            .FirstOrDefaultAsync();

        if (comment == null)
            return ProjectOperationStatus.NotFound;

        var project = await LoadProjectAsync(comment.ProjectId);
        if (project == null)
            return ProjectOperationStatus.NotFound;

        var status = CheckMemberInActiveProject(project, userId);
        if (status != ProjectOperationStatus.Success)
            return status;

        return comment.AuthorId == userId
            ? ProjectOperationStatus.Success
            : ProjectOperationStatus.Forbidden;
    }

    public async Task<ProjectOperationStatus> CanAttachToBugAsync(Guid bugId, Guid userId)
    {
        var context = await LoadBugContextAsync(bugId);
        if (context == null)
            return ProjectOperationStatus.NotFound;

        return CheckRoleInActiveProject(context.Project, userId, Role.Tester);
    }

    public async Task<ProjectOperationStatus> CanDeleteAttachmentAsync(Guid bugId, Guid attachmentId, Guid userId)
    {
        var context = await LoadBugContextAsync(bugId);
        if (context == null)
            return ProjectOperationStatus.NotFound;

        var isManager = context.Project.HasRole(userId, Role.Manager);
        var isTester = context.Project.HasRole(userId, Role.Tester);
        if (!isManager && !isTester)
            return ProjectOperationStatus.Forbidden;

        if (context.Project.Archived)
            return ProjectOperationStatus.ProjectArchived;

        var uploaderId = await db.BugAttachments
            .AsNoTracking()
            .Where(a => a.Id == attachmentId && a.BugId == bugId)
            .Select(a => (Guid?)a.UploadedById)
            .FirstOrDefaultAsync();

        if (uploaderId == null)
            return ProjectOperationStatus.NotFound;

        return isManager || uploaderId == userId
            ? ProjectOperationStatus.Success
            : ProjectOperationStatus.Forbidden;
    }

    public async Task<ProjectOperationStatus> CanPlanBugAsync(Guid bugId, Guid userId)
    {
        var context = await LoadBugContextAsync(bugId);
        if (context == null)
            return ProjectOperationStatus.NotFound;

        var status = CheckRoleInActiveProject(context.Project, userId, Role.Manager);
        if (status != ProjectOperationStatus.Success)
            return status;

        return context.Status is BugStatus.New or BugStatus.Planned
            ? ProjectOperationStatus.Success
            : ProjectOperationStatus.InvalidOperation;
    }

    public async Task<ProjectOperationStatus> CanTakeBugIntoWorkAsync(Guid bugId, Guid userId)
    {
        var context = await LoadBugContextAsync(bugId);
        if (context == null)
            return ProjectOperationStatus.NotFound;

        var status = CheckRoleInActiveProject(context.Project, userId, Role.Developer);
        if (status != ProjectOperationStatus.Success)
            return status;

        if (context.Status is not (BugStatus.New or BugStatus.Planned))
            return ProjectOperationStatus.InvalidOperation;

        if (context.AssigneeId.HasValue && context.AssigneeId != userId)
            return ProjectOperationStatus.Forbidden;

        return ProjectOperationStatus.Success;
    }

    public async Task<ProjectOperationStatus> CanSubmitFixAsync(Guid bugId, Guid userId)
    {
        var context = await LoadBugContextAsync(bugId);
        if (context == null)
            return ProjectOperationStatus.NotFound;

        var status = CheckMemberInActiveProject(context.Project, userId);
        if (status != ProjectOperationStatus.Success)
            return status;

        if (context.AssigneeId != userId)
            return ProjectOperationStatus.Forbidden;

        return context.Status == BugStatus.InProgress
            ? ProjectOperationStatus.Success
            : ProjectOperationStatus.InvalidOperation;
    }

    public async Task<ProjectOperationStatus> CanReviewFixAsync(Guid bugId, Guid userId)
    {
        var context = await LoadBugContextAsync(bugId);
        if (context == null)
            return ProjectOperationStatus.NotFound;

        var status = CheckRoleInActiveProject(context.Project, userId, Role.Tester);
        if (status != ProjectOperationStatus.Success)
            return status;

        if (context.Status != BugStatus.InReview)
            return ProjectOperationStatus.InvalidOperation;

        var developerId = await db.Fixes
            .AsNoTracking()
            .Where(f => f.BugId == bugId)
            .OrderByDescending(f => f.SubmittedAt)
            .Select(f => (Guid?)f.DeveloperId)
            .FirstOrDefaultAsync();

        if (developerId == null)
            return ProjectOperationStatus.InvalidOperation;

        if (developerId == userId && context.Project.CountMembersWithRole(Role.Tester) > 1)
            return ProjectOperationStatus.Forbidden;

        return ProjectOperationStatus.Success;
    }

    public async Task<ProjectOperationStatus> CanRejectBugAsync(Guid bugId, Guid userId)
    {
        var context = await LoadBugContextAsync(bugId);
        if (context == null)
            return ProjectOperationStatus.NotFound;

        var status = CheckRoleInActiveProject(context.Project, userId, Role.Developer);
        if (status == ProjectOperationStatus.Forbidden)
            status = CheckRoleInActiveProject(context.Project, userId, Role.Manager);

        if (status != ProjectOperationStatus.Success)
            return status;

        return context.Status is BugStatus.New or BugStatus.Planned or BugStatus.InProgress
            ? ProjectOperationStatus.Success
            : ProjectOperationStatus.InvalidOperation;
    }

    public async Task<ProjectOperationStatus> CanReopenBugAsync(Guid bugId, Guid userId)
    {
        var context = await LoadBugContextAsync(bugId);
        if (context == null)
            return ProjectOperationStatus.NotFound;

        var status = CheckRoleInActiveProject(context.Project, userId, Role.Tester);
        if (status != ProjectOperationStatus.Success)
            return status;

        return context.Status is BugStatus.Closed or BugStatus.Rejected
            ? ProjectOperationStatus.Success
            : ProjectOperationStatus.InvalidOperation;
    }

    private async Task<Project?> LoadProjectAsync(Guid projectId)
    {
        return await db.Projects
            .AsNoTracking()
            .Include(p => p.Members)
            .FirstOrDefaultAsync(p => p.Id == projectId);
    }

    private async Task<BugAccessContext?> LoadBugContextAsync(Guid bugId)
    {
        var bug = await db.Bugs
            .AsNoTracking()
            .Where(b => b.Id == bugId)
            .Select(b => new { b.ProjectId, b.Status, b.AssigneeId })
            .FirstOrDefaultAsync();

        if (bug == null)
            return null;

        var project = await LoadProjectAsync(bug.ProjectId);
        if (project == null)
            return null;

        return new BugAccessContext(project, bug.Status, bug.AssigneeId);
    }

    private static ProjectOperationStatus CheckMemberInActiveProject(Project project, Guid userId)
    {
        if (!project.IsMember(userId))
            return ProjectOperationStatus.Forbidden;

        return project.Archived
            ? ProjectOperationStatus.ProjectArchived
            : ProjectOperationStatus.Success;
    }

    private static ProjectOperationStatus CheckRoleInActiveProject(Project project, Guid userId, Role role)
    {
        if (!project.HasRole(userId, role))
            return ProjectOperationStatus.Forbidden;

        return project.Archived
            ? ProjectOperationStatus.ProjectArchived
            : ProjectOperationStatus.Success;
    }

    private sealed record BugAccessContext(Project Project, BugStatus Status, Guid? AssigneeId);
}