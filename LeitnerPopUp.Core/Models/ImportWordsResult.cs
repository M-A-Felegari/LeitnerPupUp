namespace LeitnerPopUp.Core.Models;

public sealed class ImportWordsResult
{
    public int ImportedCount { get; set; }

    public int SkippedCount { get; set; }

    public int InvalidCount { get; set; }
}
