using System.ComponentModel.DataAnnotations;

namespace EDU.Models.Dtos;

public record PlanBugRequest(
    [Required] string Justification,
    [Required] DateOnly? Deadline,
    [Required] Guid? TargetReleaseId
);