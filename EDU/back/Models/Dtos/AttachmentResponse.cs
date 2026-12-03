namespace EDU.Models.Dtos;

public class AttachmentResponse
{
    public Guid Id { get; set; }
    public Guid BugId { get; set; }
    public Guid UploadedById { get; set; }
    public string FileName { get; set; } = "";
    public string ContentType { get; set; } = "";
    public int Size { get; set; }
    public DateTime UploadedAt { get; set; }
}