using System.ComponentModel.DataAnnotations;

namespace EDU.Models.Dtos; 

public record ReasonRequest([Required] string Reason);