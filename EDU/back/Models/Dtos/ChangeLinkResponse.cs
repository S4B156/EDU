using EDU.Models.Enums;

namespace EDU.Models.Dtos;

public record ChangeLinkResponse(ChangeLinkType Type, string Url);