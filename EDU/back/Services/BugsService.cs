using EDU.Data;
using EDU.Models;
using EDU.Models.Dtos;
using EDU.Models.Enums;
using EDU.Models.ValuesObject;
using Microsoft.EntityFrameworkCore;

namespace EDU.Services;

public class BugsService(AppDbContext db) : IBugsService
{
    public async Task<(ProjectOperationStatus Status, BugDetailsResponse? Bug)> CreateBugAsync(
        Guid projectId, Guid authorId, BugDataRequest request)
    {
        var project = await db.Projects.FindAsync(projectId);
        if (project is null)
            return (ProjectOperationStatus.NotFound, null);

        var members = await GetMembersAsync(projectId);
        if (members.All(m => m.UserId != authorId))
            return (ProjectOperationStatus.Forbidden, null);

        if (project.Archived)
            return (ProjectOperationStatus.ProjectArchived, null);

        if (!await ReleaseExistsAsync(projectId, request.FoundInReleaseId!.Value))
            return (ProjectOperationStatus.InvalidOperation, null);

        var number = project.NextBugNumber();

        var now = DateTime.UtcNow;
        var bug = new Bug()
        {
            Id = Guid.NewGuid(),
            ProjectId = projectId,
            Number = number,
            Title = request.Title,
            Description = request.Description,
            StepsToReproduce = request.StepsToReproduce,
            ExpectedResult = request.ExpectedResult,
            ActualResult = request.ActualResult,
            Environment = request.Environment,
            Severity = request.Severity!.Value,
            Priority = request.Priority!.Value,
            Status = BugStatus.New,
            FoundInReleaseId = request.FoundInReleaseId.Value,
            AuthorId = authorId,
            CreatedAt = now,
            UpdatedAt = now
        };

        db.Bugs.Add(bug);
        Track(bug, authorId, "status", null, BugStatus.New.ToString());

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return (ProjectOperationStatus.AlreadyExists, null);
        }

        return await GetBugByIdAsync(bug.Id, authorId);
    }

    public async Task<(ProjectOperationStatus Status, List<BugSummaryResponse>? Bugs)> GetProjectBugsAsync(
        Guid projectId, Guid userId, BugFilterRequest filter)
    {
        if (!await db.Projects.AnyAsync(p => p.Id == projectId))
            return (ProjectOperationStatus.NotFound, null);

        if (!await db.ProjectMemberships.AnyAsync(m => m.ProjectId == projectId && m.UserId == userId))
            return (ProjectOperationStatus.Forbidden, null);

        var query = db.Bugs.AsNoTracking().Where(b => b.ProjectId == projectId);

        if (filter.Status is { } status)
            query = query.Where(b => b.Status == status);
        if (filter.Severity is { } severity)
            query = query.Where(b => b.Severity == severity);
        if (filter.Priority is { } priority)
            query = query.Where(b => b.Priority == priority);
        if (filter.AuthorId is { } authorId)
            query = query.Where(b => b.AuthorId == authorId);
        if (filter.AssigneeId is { } assigneeId)
            query = query.Where(b => b.AssigneeId == assigneeId);
        if (filter.ReleaseId is { } releaseId)
            query = query.Where(b => b.FoundInReleaseId == releaseId || b.TargetReleaseId == releaseId);
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var text = filter.Search.Trim().ToLower();
            query = query.Where(b => b.Title.ToLower().Contains(text) || b.Description.ToLower().Contains(text));
        }

        var bugs = await query
            .OrderByDescending(b => b.Number)
            .Select(b => new BugSummaryResponse(
                b.Id, b.Number, b.Title, b.Severity, b.Priority, b.Status,
                b.AuthorId, b.AssigneeId, b.Deadline, b.CreatedAt, b.UpdatedAt))
            .ToListAsync();

        return (ProjectOperationStatus.Success, bugs);
    }

    public async Task<(ProjectOperationStatus Status, BugDetailsResponse? Bug)> GetBugByIdAsync(
        Guid bugId, Guid userId)
    {
        var (status, bug, _) = await OpenAsync(bugId, userId, false);
        if (bug is null)
            return (status, null);

        return (ProjectOperationStatus.Success, ToDetails(bug));
    }

    public async Task<(ProjectOperationStatus Status, BugDetailsResponse? Bug)> UpdateBugAsync(
        Guid bugId, Guid actorId, BugDataRequest request)
    {
        var (status, bug, _) = await OpenAsync(bugId, actorId, true);
        if (bug is null)
            return (status, null);

        var foundIn = request.FoundInReleaseId!.Value;
        if (!await ReleaseExistsAsync(bug.ProjectId, foundIn))
            return (ProjectOperationStatus.InvalidOperation, null);

        var changed = false;
        changed |= Track(bug, actorId, "title", bug.Title, request.Title);
        changed |= Track(bug, actorId, "description", bug.Description, request.Description);
        changed |= Track(bug, actorId, "stepsToReproduce", bug.StepsToReproduce, request.StepsToReproduce);
        changed |= Track(bug, actorId, "expectedResult", bug.ExpectedResult, request.ExpectedResult);
        changed |= Track(bug, actorId, "actualResult", bug.ActualResult, request.ActualResult);
        changed |= Track(bug, actorId, "environment", bug.Environment, request.Environment);
        changed |= Track(bug, actorId, "severity", bug.Severity.ToString(), request.Severity!.Value.ToString());
        changed |= Track(bug, actorId, "priority", bug.Priority.ToString(), request.Priority!.Value.ToString());
        changed |= Track(bug, actorId, "foundInRelease", bug.FoundInReleaseId.ToString(), foundIn.ToString());

        bug.Title = request.Title;
        bug.Description = request.Description;
        bug.StepsToReproduce = request.StepsToReproduce;
        bug.ExpectedResult = request.ExpectedResult;
        bug.ActualResult = request.ActualResult;
        bug.Environment = request.Environment;
        bug.Severity = request.Severity.Value;
        bug.Priority = request.Priority.Value;
        bug.FoundInReleaseId = foundIn;

        if (changed)
            Notify(bug, actorId, "данные изменены");

        await db.SaveChangesAsync();
        return (ProjectOperationStatus.Success, ToDetails(bug));
    }

    public async Task<(ProjectOperationStatus Status, BugDetailsResponse? Bug)> PlanBugAsync(
        Guid bugId, Guid actorId, PlanBugRequest request)
    {
        var (status, bug, members) = await OpenAsync(bugId, actorId, true);
        if (bug is null)
            return (status, null);

        if (!HasRole(members, actorId, Role.Manager))
            return (ProjectOperationStatus.Forbidden, null);

        if (bug.Status is not (BugStatus.New or BugStatus.Planned))
            return (ProjectOperationStatus.InvalidOperation, null);

        var target = request.TargetReleaseId!.Value;
        if (!await ReleaseExistsAsync(bug.ProjectId, target))
            return (ProjectOperationStatus.InvalidOperation, null);

        Track(bug, actorId, "justification", bug.Justification, request.Justification);
        Track(bug, actorId, "deadline", bug.Deadline?.ToString("O"), request.Deadline!.Value.ToString("O"));
        Track(bug, actorId, "targetRelease", bug.TargetReleaseId?.ToString(), target.ToString());

        bug.Justification = request.Justification;
        bug.Deadline = request.Deadline.Value;
        bug.TargetReleaseId = target;
        Move(bug, actorId, BugStatus.Planned);

        Notify(bug, actorId, "запланирован");
        await db.SaveChangesAsync();
        return (ProjectOperationStatus.Success, ToDetails(bug));
    }

    public async Task<(ProjectOperationStatus Status, BugDetailsResponse? Bug)> TakeIntoWorkAsync(
        Guid bugId, Guid actorId)
    {
        var (status, bug, members) = await OpenAsync(bugId, actorId, true);
        if (bug is null)
            return (status, null);

        if (!HasRole(members, actorId, Role.Developer))
            return (ProjectOperationStatus.Forbidden, null);

        if (bug.AssigneeId is { } assignee && assignee != actorId)
            return (ProjectOperationStatus.Forbidden, null);

        if (bug.Status is not (BugStatus.New or BugStatus.Planned))
            return (ProjectOperationStatus.InvalidOperation, null);

        Track(bug, actorId, "assignee", bug.AssigneeId?.ToString(), actorId.ToString());
        bug.AssigneeId = actorId;
        Move(bug, actorId, BugStatus.InProgress);

        Notify(bug, actorId, "взят в работу");
        await db.SaveChangesAsync();
        return (ProjectOperationStatus.Success, ToDetails(bug));
    }

    public async Task<(ProjectOperationStatus Status, BugDetailsResponse? Bug)> SubmitFixAsync(
        Guid bugId, Guid actorId, SubmitFixRequest request)
    {
        var (status, bug, _) = await OpenAsync(bugId, actorId, true);
        if (bug is null)
            return (status, null);

        if (bug.AssigneeId != actorId)
            return (ProjectOperationStatus.Forbidden, null);

        if (bug.Status != BugStatus.InProgress)
            return (ProjectOperationStatus.InvalidOperation, null);

        var releaseId = request.ReleaseId!.Value;
        if (request.Links.Count == 0 || !await ReleaseExistsAsync(bug.ProjectId, releaseId))
            return (ProjectOperationStatus.InvalidOperation, null);

        db.Fixes.Add(new Fix
        {
            Id = Guid.NewGuid(),
            BugId = bug.Id,
            DeveloperId = actorId,
            ReleaseId = releaseId,
            SubmittedAt = DateTime.UtcNow,
            Comment = request.Comment,
            Links = request.Links
                .Select(l => new ChangeLink() { Type = l.Type!.Value, Url = l.Url })
                .ToList()
        });

        Move(bug, actorId, BugStatus.InReview);

        Notify(bug, actorId, "исправление отправлено на проверку");
        await db.SaveChangesAsync();
        return (ProjectOperationStatus.Success, ToDetails(bug));
    }

    public async Task<(ProjectOperationStatus Status, BugDetailsResponse? Bug)> ReviewFixAsync(
        Guid bugId, Guid actorId, ReviewFixRequest request)
    {
        var (status, bug, members) = await OpenAsync(bugId, actorId, true);
        if (bug is null)
            return (status, null);

        if (!HasRole(members, actorId, Role.Tester))
            return (ProjectOperationStatus.Forbidden, null);

        if (bug.Status != BugStatus.InReview)
            return (ProjectOperationStatus.InvalidOperation, null);

        var fix = bug.Fixes
            .Where(f => f.Review is null)
            .OrderByDescending(f => f.SubmittedAt)
            .FirstOrDefault();
        if (fix is null)
            return (ProjectOperationStatus.InvalidOperation, null);

        var testers = members.Count(m => m.HasRole(Role.Tester));
        if (fix.DeveloperId == actorId && testers > 1)
            return (ProjectOperationStatus.Forbidden, null);

        var verdict = request.Verdict!.Value;
        var review = new FixReview
        {
            Id = Guid.NewGuid(),
            Verdict = verdict,
            Comment = request.Comment,
            ReviewerId = actorId,
            ReviewedAt = DateTime.UtcNow
        };

        fix.Review = review;
        db.Add(review);

        if (verdict == ReviewVerdict.Accepted)
        {
            Move(bug, actorId, BugStatus.Closed);
            Notify(bug, actorId, "исправление принято, баг закрыт");
        }
        else
        {
            Move(bug, actorId, BugStatus.InProgress);
            Notify(bug, actorId, "исправление возвращено на доработку");
        }

        await db.SaveChangesAsync();
        return (ProjectOperationStatus.Success, ToDetails(bug));
    }

    public async Task<(ProjectOperationStatus Status, BugDetailsResponse? Bug)> RejectBugAsync(
        Guid bugId, Guid actorId, ReasonRequest request)
    {
        var (status, bug, members) = await OpenAsync(bugId, actorId, true);
        if (bug is null)
            return (status, null);

        if (!HasRole(members, actorId, Role.Developer))
            return (ProjectOperationStatus.Forbidden, null);

        if (bug.Status is not (BugStatus.New or BugStatus.Planned or BugStatus.InProgress))
            return (ProjectOperationStatus.InvalidOperation, null);

        Track(bug, actorId, "rejectReason", null, request.Reason);
        Move(bug, actorId, BugStatus.Rejected);

        Notify(bug, actorId, "отклонён");
        await db.SaveChangesAsync();
        return (ProjectOperationStatus.Success, ToDetails(bug));
    }

    public async Task<(ProjectOperationStatus Status, BugDetailsResponse? Bug)> ReopenBugAsync(
        Guid bugId, Guid actorId, ReasonRequest request)
    {
        var (status, bug, members) = await OpenAsync(bugId, actorId, true);
        if (bug is null)
            return (status, null);

        if (!HasRole(members, actorId, Role.Tester))
            return (ProjectOperationStatus.Forbidden, null);

        if (bug.Status is not (BugStatus.Closed or BugStatus.Rejected))
            return (ProjectOperationStatus.InvalidOperation, null);

        Track(bug, actorId, "reopenReason", null, request.Reason);
        Move(bug, actorId, BugStatus.New);

        Notify(bug, actorId, "открыт повторно");
        await db.SaveChangesAsync();
        return (ProjectOperationStatus.Success, ToDetails(bug));
    }

    public async Task<(ProjectOperationStatus Status, CommentResponse? Comment)> AddCommentAsync(
        Guid bugId, Guid actorId, CommentRequest request)
    {
        var (status, bug, _) = await OpenAsync(bugId, actorId, true);
        if (bug is null)
            return (status, null);

        var comment = new Comment
        {
            Id = Guid.NewGuid(),
            BugId = bug.Id,
            AuthorId = actorId,
            Text = request.Text,
            CreatedAt = DateTime.UtcNow
        };

        db.Comments.Add(comment);
        Notify(bug, actorId, "новый комментарий");
        await db.SaveChangesAsync();
        return (ProjectOperationStatus.Success, ToComment(comment));
    }

    public async Task<(ProjectOperationStatus Status, CommentResponse? Comment)> EditCommentAsync(
        Guid bugId, Guid commentId, Guid actorId, CommentRequest request)
    {
        var (status, bug, _) = await OpenAsync(bugId, actorId, true);
        if (bug is null)
            return (status, null);

        var comment = bug.Comments.FirstOrDefault(c => c.Id == commentId);
        if (comment is null)
            return (ProjectOperationStatus.NotFound, null);

        if (comment.AuthorId != actorId)
            return (ProjectOperationStatus.Forbidden, null);

        comment.Text = request.Text;
        comment.EditedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        return (ProjectOperationStatus.Success, ToComment(comment));
    }

    public async Task<(ProjectOperationStatus Status, List<BugHistoryResponse>? History)> GetHistoryAsync(
        Guid bugId, Guid userId)
    {
        var (status, bug, _) = await OpenAsync(bugId, userId, false);
        if (bug is null)
            return (status, null);

        var history = await db.HistoryEntries
            .AsNoTracking()
            .Where(h => h.BugId == bugId)
            .OrderBy(h => h.CreatedAt)
            .Select(h => new BugHistoryResponse(h.Id, h.InitiatorId, h.Field, h.OldValue, h.NewValue, h.CreatedAt))
            .ToListAsync();

        return (ProjectOperationStatus.Success, history);
    }

    private async Task<(ProjectOperationStatus Status, Bug? Bug, List<ProjectMembership> Members)> OpenAsync(
        Guid bugId, Guid userId, bool forWrite)
    {
        var bug = await db.Bugs
            .Include(b => b.Project)
            .Include(b => b.Comments)
            .Include(b => b.Fixes).ThenInclude(f => f.Links)
            .Include(b => b.Fixes).ThenInclude(f => f.Review)
            .AsSplitQuery()
            .FirstOrDefaultAsync(b => b.Id == bugId);

        if (bug is null)
            return (ProjectOperationStatus.NotFound, null, []);

        var members = await GetMembersAsync(bug.ProjectId);
        if (members.All(m => m.UserId != userId))
            return (ProjectOperationStatus.Forbidden, null, members);

        if (forWrite && bug.Project.Archived)
            return (ProjectOperationStatus.ProjectArchived, null, members);

        return (ProjectOperationStatus.Success, bug, members);
    }

    private Task<List<ProjectMembership>> GetMembersAsync(Guid projectId) =>
        db.ProjectMemberships.AsNoTracking().Where(m => m.ProjectId == projectId).ToListAsync();

    private Task<bool> ReleaseExistsAsync(Guid projectId, Guid releaseId) =>
        db.Releases.AnyAsync(r => r.Id == releaseId && r.ProjectId == projectId);

    private static bool HasRole(List<ProjectMembership> members, Guid userId, Role role) =>
        members.Any(m => m.UserId == userId && m.HasRole(role));

    private bool Track(Bug bug, Guid actorId, string field, string? oldValue, string? newValue)
    {
        if (oldValue == newValue)
            return false;

        var now = DateTime.UtcNow;
        db.HistoryEntries.Add(new HistoryEntry
        {
            Id = Guid.NewGuid(),
            BugId = bug.Id,
            InitiatorId = actorId,
            Field = field,
            OldValue = oldValue,
            NewValue = newValue,
            CreatedAt = now
        });
        bug.UpdatedAt = now;
        return true;
    }

    private void Move(Bug bug, Guid actorId, BugStatus to)
    {
        Track(bug, actorId, "status", bug.Status.ToString(), to.ToString());
        bug.Status = to;
    }

    private void Notify(Bug bug, Guid actorId, string text)
    {
        var recipients = new[] { (Guid?)bug.AuthorId, bug.AssigneeId }
            .OfType<Guid>()
            .Where(id => id != actorId)
            .Distinct();

        foreach (var recipientId in recipients)
        {
            db.Notifications.Add(new Notification
            {
                Id = Guid.NewGuid(),
                RecipientId = recipientId,
                BugId = bug.Id,
                Message = $"Баг #{bug.Number} «{bug.Title}»: {text}",
                Read = false,
                CreatedAt = DateTime.UtcNow
            });
        }
    }

    private static CommentResponse ToComment(Comment c) =>
        new(c.Id, c.AuthorId, c.Text, c.CreatedAt, c.EditedAt);

    private static FixResponse ToFix(Fix f) => new(
        f.Id,
        f.DeveloperId,
        f.ReleaseId,
        f.SubmittedAt,
        f.Comment,
        f.Links.Select(l => new ChangeLinkResponse(l.Type, l.Url)).ToList(),
        f.Review is null
            ? null
            : new FixReviewResponse(f.Review.Verdict, f.Review.Comment, f.Review.ReviewerId, f.Review.ReviewedAt));

    private static BugDetailsResponse ToDetails(Bug b) => new(
        b.Id,
        b.ProjectId,
        b.Number,
        b.Title,
        b.Description,
        b.StepsToReproduce,
        b.ExpectedResult,
        b.ActualResult,
        b.Environment,
        b.Severity,
        b.Priority,
        b.Status,
        b.Justification,
        b.Deadline,
        b.FoundInReleaseId,
        b.TargetReleaseId,
        b.Fixes
            .Where(f => f.Review?.Verdict == ReviewVerdict.Accepted)
            .OrderByDescending(f => f.Review!.ReviewedAt)
            .Select(f => (Guid?)f.ReleaseId)
            .FirstOrDefault(),
        b.AuthorId,
        b.AssigneeId,
        b.CreatedAt,
        b.UpdatedAt,
        b.Comments.OrderBy(c => c.CreatedAt).Select(ToComment).ToList(),
        b.Fixes.OrderBy(f => f.SubmittedAt).Select(ToFix).ToList());
}