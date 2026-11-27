using System.ComponentModel.DataAnnotations;

namespace EDU.Models.Dtos;

public class CreateReleaseRequest
{
    [Required, MaxLength(50)]
    public string? Version { get; set; }

    private string _description = "";

    [MaxLength(4000)]
    public string? Description
    {
        get => _description;
        set => _description = value ?? "";
    }

    public DateOnly? ReleaseDate { get; set; }
}