using EDU.Data;
using EDU.Models;
using EDU.Models.Dtos;
using EDU.Models.Enums;
using EDU.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EDU.Services;

public class BugAttachmentsService(AppDbContext db, IAccessPolicy policy) : IBugAttachments
{
    public async Task<(AttachmentOperationStatus Status, AttachmentResponse? Attachment)> AddAsync(
        Guid bugId, Guid actorId, string? fileName, byte[] data)
    {
        var access = await policy.CanAttachToBugAsync(bugId, actorId);
        if (access != ProjectOperationStatus.Success)
            return (ToStatus(access), null);

        if (data.Length == 0)
            return (AttachmentOperationStatus.InvalidFile, null);

        if (data.Length > BugAttachment.MaxSizeBytes)
            return (AttachmentOperationStatus.TooLarge, null);

        var contentType = DetectImageType(data);
        if (contentType == null)
            return (AttachmentOperationStatus.InvalidFile, null);

        if (await db.BugAttachments.CountAsync(a => a.BugId == bugId) >= BugAttachment.MaxPerBug)
            return (AttachmentOperationStatus.LimitReached, null);

        var attachment = new BugAttachment
        {
            Id = Guid.NewGuid(),
            BugId = bugId,
            UploadedById = actorId,
            FileName = NormalizeName(fileName),
            ContentType = contentType,
            Size = data.Length,
            Content = data,
            UploadedAt = DateTime.UtcNow
        };

        db.BugAttachments.Add(attachment);
        await db.SaveChangesAsync();

        return (AttachmentOperationStatus.Success, new AttachmentResponse
        {
            Id = attachment.Id,
            BugId = attachment.BugId,
            UploadedById = attachment.UploadedById,
            FileName = attachment.FileName,
            ContentType = attachment.ContentType,
            Size = attachment.Size,
            UploadedAt = attachment.UploadedAt
        });
    }

    public async Task<(AttachmentOperationStatus Status, List<AttachmentResponse>? Attachments)> GetListAsync(
        Guid bugId, Guid userId)
    {
        var access = await policy.CanViewBugAsync(bugId, userId);
        if (access != ProjectOperationStatus.Success)
            return (ToStatus(access), null);

        var items = await db.BugAttachments
            .AsNoTracking()
            .Where(a => a.BugId == bugId)
            .OrderBy(a => a.UploadedAt)
            .Select(a => new AttachmentResponse
            {
                Id = a.Id,
                BugId = a.BugId,
                UploadedById = a.UploadedById,
                FileName = a.FileName,
                ContentType = a.ContentType,
                Size = a.Size,
                UploadedAt = a.UploadedAt
            })
            .ToListAsync();

        return (AttachmentOperationStatus.Success, items);
    }

    public async Task<(AttachmentOperationStatus Status, AttachmentFile? File)> GetFileAsync(
        Guid bugId, Guid attachmentId, Guid userId)
    {
        var access = await policy.CanViewBugAsync(bugId, userId);
        if (access != ProjectOperationStatus.Success)
            return (ToStatus(access), null);

        var file = await db.BugAttachments
            .AsNoTracking()
            .Where(a => a.Id == attachmentId && a.BugId == bugId)
            .Select(a => new AttachmentFile(a.ContentType, a.Content))
            .FirstOrDefaultAsync();

        return file == null
            ? (AttachmentOperationStatus.NotFound, null)
            : (AttachmentOperationStatus.Success, file);
    }

    public async Task<AttachmentOperationStatus> DeleteAsync(Guid bugId, Guid attachmentId, Guid actorId)
    {
        var access = await policy.CanDeleteAttachmentAsync(bugId, attachmentId, actorId);
        if (access != ProjectOperationStatus.Success)
            return ToStatus(access);

        await db.BugAttachments.Where(a => a.Id == attachmentId).ExecuteDeleteAsync();

        return AttachmentOperationStatus.Success;
    }

    private static AttachmentOperationStatus ToStatus(ProjectOperationStatus status) => status switch
    {
        ProjectOperationStatus.Success => AttachmentOperationStatus.Success,
        ProjectOperationStatus.NotFound => AttachmentOperationStatus.NotFound,
        ProjectOperationStatus.ProjectArchived => AttachmentOperationStatus.ProjectArchived,
        _ => AttachmentOperationStatus.Forbidden
    };

    private static string NormalizeName(string? fileName)
    {
        var name = Path.GetFileName(fileName ?? "").Trim();
        if (name.Length == 0)
            name = "photo";

        return name.Length > 255 ? name[..255] : name;
    }

    private static string? DetectImageType(byte[] d)
    {
        if (d.Length >= 8 && d[0] == 0x89 && d[1] == 0x50 && d[2] == 0x4E && d[3] == 0x47)
            return "image/png";

        if (d.Length >= 3 && d[0] == 0xFF && d[1] == 0xD8 && d[2] == 0xFF)
            return "image/jpeg";

        if (d.Length >= 6 && d[0] == 'G' && d[1] == 'I' && d[2] == 'F' && d[3] == '8')
            return "image/gif";

        if (d.Length >= 12 && d[0] == 'R' && d[1] == 'I' && d[2] == 'F' && d[3] == 'F'
            && d[8] == 'W' && d[9] == 'E' && d[10] == 'B' && d[11] == 'P')
            return "image/webp";

        return null;
    }
}