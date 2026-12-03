namespace EDU.Models;

public class BugAttachment
{
    public const int MaxSizeBytes = 5 * 1024 * 1024;
    public const int MaxPerBug = 10;

    public Guid Id { get; set; }
    public Guid BugId { get; set; }
    public Guid UploadedById { get; set; }
    public string FileName { get; set; } = "";
    public string ContentType { get; set; } = "";
    public int Size { get; set; }
    public byte[] Content { get; set; } = [];
    public DateTime UploadedAt { get; set; }
}