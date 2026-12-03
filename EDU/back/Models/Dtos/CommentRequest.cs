using System.ComponentModel.DataAnnotations;

namespace EDU.Models.Dtos;

public record CommentRequest([Required] string Text);