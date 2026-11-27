using System.ComponentModel.DataAnnotations;
using EDU.Models.Enums;

namespace EDU.Models.Dtos;

public class AddProjectMemberRequest
{
    public Guid UserId { get; set; }

    [MinLength(1, ErrorMessage = "Нужна хотя бы одна роль")]
    public List<Role> Roles { get; set; } = new();
}