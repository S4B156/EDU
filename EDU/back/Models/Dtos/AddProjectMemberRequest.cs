using System.ComponentModel.DataAnnotations;
using EDU.Models.Enums;

namespace EDU.Models.Dtos;

public class AddProjectMemberRequest
{
    [Required]
    public Guid UserId { get; set; }

    [Required, MinLength(1)]
    public List<Role> Roles { get; set; } = new();
}