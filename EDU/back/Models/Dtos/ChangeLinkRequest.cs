namespace EDU.Models.Dtos;

public record ChangeLinkRequest(
    [Required] LinkType? Type,
    [Required, Url] string Url);