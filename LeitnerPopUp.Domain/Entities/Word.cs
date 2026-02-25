namespace LeitnerPopUp.Domain.Entities
{
    public class Word
    {
        public int Id { get; set; }
        public string Text { get; set; } = string.Empty;
        public string? Meaning { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? LastReviewedAt { get; set; }
        public int Box { get; set; } = 1; // Leitner box number
        public bool IsKnown { get; set; } = false; // آخرین وضعیت یادگیری
    }
} 