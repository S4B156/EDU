using EDU.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace EDU.Models.Dtos;

public record BugDataRequest(
    [Required] string Title,
    [Required] string Description,
    [Required] string StepsToReproduce,
    [Required] string ExpectedResult,
    [Required] string ActualResult,
    [Required] string Environment,
    [Required] Severity? Severity,
    [Required] Priority? Priority,
    [Required] Guid? FoundInReleaseId
    );