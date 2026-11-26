using System.ComponentModel.DataAnnotations;

namespace EDU.Models.Dtos;

public class CreateProjectRequest
{
    [Required, MaxLength(200)]
    public string? Name { get; set; }

    [Required, MaxLength(4000)]
    public string? Description { get; set; }

    [MaxLength(2000), Url]
    public string? RepositoryUrl { get; set; }
}