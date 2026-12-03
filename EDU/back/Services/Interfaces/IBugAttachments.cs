using EDU.Models.Dtos;
using EDU.Models.Enums;

namespace EDU.Services;

public interface IBugAttachments
{
    Task<(AttachmentOperationStatus Status, AttachmentResponse? Attachment)> AddAsync(
        Guid bugId, Guid actorId, string? fileName, byte[] data);

    Task<(AttachmentOperationStatus Status, List<AttachmentResponse>? Attachments)> GetListAsync(
        Guid bugId, Guid userId);

    Task<(AttachmentOperationStatus Status, AttachmentFile? File)> GetFileAsync(
        Guid bugId, Guid attachmentId, Guid userId);

    Task<AttachmentOperationStatus> DeleteAsync(Guid bugId, Guid attachmentId, Guid actorId);
}