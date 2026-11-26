using System.ComponentModel.DataAnnotations;

namespace EDU.Models.Dtos;

public class CreateReleaseRequest
{
    [Required, MaxLength(50)]
    public string? Version { get; set; }

    [Required, MaxLength(4000)]
    public string? Description { get; set; }

    public DateOnly? ReleaseDate { get; set; }
}