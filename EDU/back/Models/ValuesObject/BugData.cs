using EDU.Models.Enums;

namespace EDU.Models.ValuesObject;

public record BugData(
    string Title,
    string Description,
    string StepsToReproduce,
    string ExpectedResult,
    string ActualResult,
    string Environment,
    Guid FoundInReleaseId,
    Severity Severity,
    Priority Priority)
{
    public List<string> MissingFields()
    {
        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(Title)) missing.Add(nameof(Title));
        if (string.IsNullOrWhiteSpace(Description)) missing.Add(nameof(Description));
        if (string.IsNullOrWhiteSpace(StepsToReproduce)) missing.Add(nameof(StepsToReproduce));
        if (string.IsNullOrWhiteSpace(ExpectedResult)) missing.Add(nameof(ExpectedResult));
        if (string.IsNullOrWhiteSpace(ActualResult)) missing.Add(nameof(ActualResult));
        if (string.IsNullOrWhiteSpace(Environment)) missing.Add(nameof(Environment));
        if (FoundInReleaseId == Guid.Empty) missing.Add(nameof(FoundInReleaseId));
        return missing;
    }
}