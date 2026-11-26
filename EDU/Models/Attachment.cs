using EDU.Models.Enums;

namespace EDU.Models;

public class Attachment
{
    public Guid Id { get; set; }

    public Guid BugId { get; set; }
    public Bug Bug { get; set; } = null!;

    public AttachmentType Type { get; set; }
    public string FileName { get; set; } = null!;
    public string ContentType { get; set; } = null!;
    public long SizeBytes { get; set; }
    public string StorageKey { get; set; } = null!;
    public DateTime UploadedAt { get; set; }
}
