namespace LeitnerPopUp.Core.Entities;

public sealed class WordCard
{
    public Guid Id { get; set; }

    public string Text { get; set; } = string.Empty;

    public string? Translation { get; set; }

    public int Level { get; set; } = 1;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? LastReviewedAtUtc { get; set; }

    public DateTime NextReviewAtUtc { get; set; }
}
