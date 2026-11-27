using System.ComponentModel.DataAnnotations;
using EDU.Validations;

namespace EDU.Models.Dtos;

public class RegisterRequest
{
    [Required, MaxLength(200)]
    public string? Name { get; set; }

    [Required, EmailAddress, MaxLength(320)]
    public string? Email { get; set; }

    [Required, ValidPassword]
    public string? Password { get; set; }
}