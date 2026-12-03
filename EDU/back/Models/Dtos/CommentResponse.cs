namespace EDU.Models.Dtos;

public record CommentResponse(
    Guid Id,
    Guid AuthorId,
    string Text,
    DateTime CreatedAt,
    DateTime? EditedAt);