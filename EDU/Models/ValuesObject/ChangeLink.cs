using EDU.Models.Enums;

namespace EDU.Models.ValuesObject;

public class ChangeLink
{
    public ChangeLinkType Type { get; set; }
    public string Url { get; set; } = null!;
}
