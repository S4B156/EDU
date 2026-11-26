namespace EDU.Models.Dtos;

public class ReleaseResponse
{
    public Guid Id { get; set; }
    public string Version { get; set; } = "";
    public string Description { get; set; } = "";
    public DateOnly? ReleaseDate { get; set; }
}