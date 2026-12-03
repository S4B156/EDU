using System.ComponentModel.DataAnnotations;
using EDU.Models.Enums;

namespace EDU.Models.Dtos;

public record ReviewFixRequest(
    [Required] ReviewVerdict? Verdict,
    string? Comment);