using System.ComponentModel.DataAnnotations;
using EDU.Models.Enums;

namespace EDU.Models.Dtos;

public class ChangeMemberRolesRequest
{
    [Required, MinLength(1)]
    public List<Role> Roles { get; set; } = new();
}