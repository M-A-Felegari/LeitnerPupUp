using LeitnerPopUp.Core.Entities;

namespace LeitnerPopUp.Core.Models;

public sealed class LeitnerLevelGroup
{
    public int Level { get; init; }

    public int IntervalDays { get; init; }

    public int TotalWords { get; init; }

    public int DueNowWords { get; init; }

    public IReadOnlyList<WordCard> Words { get; init; } = [];
}
