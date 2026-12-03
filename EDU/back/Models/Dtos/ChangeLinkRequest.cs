using System.ComponentModel.DataAnnotations;
using EDU.Models.Enums;

namespace EDU.Models.Dtos;

public record ChangeLinkRequest(
    [Required] ChangeLinkType? Type,
    [Required, Url] string Url);