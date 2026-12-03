using System.ComponentModel.DataAnnotations;

namespace EDU.Models.Dtos;

public record SubmitFixRequest(
    [Required] Guid? ReleaseId,
    [Required, MinLength(1)] List<ChangeLinkRequest> Links,
    string? Comment
    );