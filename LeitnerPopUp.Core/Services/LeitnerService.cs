using LeitnerPopUp.Core.Configuration;
using LeitnerPopUp.Core.Contracts;
using LeitnerPopUp.Core.Data;
using LeitnerPopUp.Core.Entities;
using LeitnerPopUp.Core.Models;
using System.Globalization;
using Microsoft.EntityFrameworkCore;

namespace LeitnerPopUp.Core.Services;

public sealed class LeitnerService(LeitnerDbContext dbContext, LeitnerSettings settings) : ILeitnerService
{
    public async Task<WordCard> AddWordAsync(string text, string? translation, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ArgumentException("Word text is required.", nameof(text));
        }

        var normalizedText = text.Trim();
        var normalizedTranslation = string.IsNullOrWhiteSpace(translation) ? null : translation.Trim();

        var exists = await dbContext.WordCards.AnyAsync(x => x.Text == normalizedText, cancellationToken);
        if (exists)
        {
            throw new InvalidOperationException("This word already exists.");
        }

        var card = new WordCard
        {
            Id = Guid.NewGuid(),
            Text = normalizedText,
            Translation = normalizedTranslation,
            Level = 1,
            CreatedAtUtc = utcNow,
            NextReviewAtUtc = BuildNextReviewDateUtc(utcNow, 1)
        };

        dbContext.WordCards.Add(card);
        await dbContext.SaveChangesAsync(cancellationToken);
        return card;
    }

    public async Task<IReadOnlyList<WordCard>> GetDueWordsAsync(DateTime utcNow, int maxCount, CancellationToken cancellationToken = default)
    {
        var safeCount = maxCount <= 0 ? settings.DueBatchSize : maxCount;
        var tomorrowStartUtc = utcNow.Date.AddDays(1);

        return await dbContext.WordCards
            .AsNoTracking()
            .Where(x => x.NextReviewAtUtc < tomorrowStartUtc)
            .OrderBy(x => x.NextReviewAtUtc)
            .ThenBy(x => x.Level)
            .Take(safeCount)
            .ToListAsync(cancellationToken);
    }

    public async Task ReviewWordAsync(Guid cardId, bool remembered, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        var card = await dbContext.WordCards.FirstOrDefaultAsync(x => x.Id == cardId, cancellationToken);
        if (card is null)
        {
            throw new InvalidOperationException("Word not found.");
        }

        var maxLevel = settings.LevelIntervalsDays.Count;
        if (maxLevel <= 0)
        {
            throw new InvalidOperationException("Leitner level intervals are not configured.");
        }

        if (remembered)
        {
            card.Level = Math.Min(card.Level + 1, maxLevel);
        }
        else
        {
            card.Level = Math.Max(card.Level - 1, 1);
        }

        card.LastReviewedAtUtc = utcNow;
        card.NextReviewAtUtc = BuildNextReviewDateUtc(utcNow, card.Level);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<int> GetTotalWordsAsync(CancellationToken cancellationToken = default)
    {
        return dbContext.WordCards.CountAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<WordCard>> GetDueTodayWordsAsync(DateTime utcNow, CancellationToken cancellationToken = default)
    {
        var start = utcNow.Date;
        var end = start.AddDays(1);

        return await dbContext.WordCards
            .AsNoTracking()
            .Where(x => x.NextReviewAtUtc >= start && x.NextReviewAtUtc < end)
            .OrderBy(x => x.NextReviewAtUtc)
            .ThenBy(x => x.Level)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<LeitnerLevelGroup>> GetLevelGroupsAsync(DateTime utcNow, CancellationToken cancellationToken = default)
    {
        var maxLevel = settings.LevelIntervalsDays.Count;
        if (maxLevel <= 0)
        {
            return [];
        }

        var allCards = await dbContext.WordCards
            .AsNoTracking()
            .OrderBy(x => x.Level)
            .ThenBy(x => x.NextReviewAtUtc)
            .ThenBy(x => x.Text)
            .ToListAsync(cancellationToken);

        var groups = new List<LeitnerLevelGroup>(maxLevel);
        for (var level = 1; level <= maxLevel; level++)
        {
            var cards = allCards.Where(x => x.Level == level).ToList();
            groups.Add(new LeitnerLevelGroup
            {
                Level = level,
                IntervalDays = settings.LevelIntervalsDays[level - 1],
                TotalWords = cards.Count,
                DueNowWords = cards.Count(x => x.NextReviewAtUtc <= utcNow),
                Words = cards
            });
        }

        return groups;
    }

    public async Task<IReadOnlyList<WordCard>> GetWordsByLevelAsync(int level, CancellationToken cancellationToken = default)
    {
        if (level <= 0)
        {
            return [];
        }

        return await dbContext.WordCards
            .AsNoTracking()
            .Where(x => x.Level == level)
            .OrderBy(x => x.NextReviewAtUtc)
            .ThenBy(x => x.Text)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<WordCard>> GetAllWordsAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.WordCards
            .AsNoTracking()
            .OrderBy(x => x.Level)
            .ThenBy(x => x.NextReviewAtUtc)
            .ThenBy(x => x.Text)
            .ToListAsync(cancellationToken);
    }

    public async Task DeleteWordAsync(Guid cardId, CancellationToken cancellationToken = default)
    {
        var card = await dbContext.WordCards.FirstOrDefaultAsync(x => x.Id == cardId, cancellationToken);
        if (card is null)
        {
            return;
        }

        dbContext.WordCards.Remove(card);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<string> ExportWordsToCsvAsync(CancellationToken cancellationToken = default)
    {
        var words = await dbContext.WordCards
            .AsNoTracking()
            .OrderBy(x => x.Level)
            .ThenBy(x => x.NextReviewAtUtc)
            .ThenBy(x => x.Text)
            .ToListAsync(cancellationToken);

        return CsvWordSerializer.Serialize(words);
    }

    public async Task<ImportWordsResult> ImportWordsFromCsvAsync(string csvContent, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        var result = new ImportWordsResult();
        var rows = CsvWordSerializer.Parse(csvContent);
        if (rows.Count == 0)
        {
            return result;
        }

        var existingWords = await dbContext.WordCards
            .Select(x => x.Text)
            .ToListAsync(cancellationToken);

        var existingSet = new HashSet<string>(existingWords, StringComparer.OrdinalIgnoreCase);
        var maxLevel = Math.Max(1, settings.LevelIntervalsDays.Count);
        var hasHeader = rows[0].Length > 0 && rows[0][0].Trim().Equals("Text", StringComparison.OrdinalIgnoreCase);
        var startIndex = hasHeader ? 1 : 0;

        for (var i = startIndex; i < rows.Count; i++)
        {
            var row = rows[i];
            if (row.Length == 0)
            {
                continue;
            }

            var text = row.ElementAtOrDefault(0)?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(text))
            {
                result.InvalidCount++;
                continue;
            }

            if (!existingSet.Add(text))
            {
                result.SkippedCount++;
                continue;
            }

            var translation = row.ElementAtOrDefault(1)?.Trim();
            var level = ParseLevel(row.ElementAtOrDefault(2), maxLevel);
            var createdAt = ParseUtcOrFallback(row.ElementAtOrDefault(3), utcNow);
            var lastReviewed = ParseNullableUtc(row.ElementAtOrDefault(4));
            var nextReview = ParseUtcOrFallback(
                row.ElementAtOrDefault(5),
                utcNow.AddDays(GetIntervalDaysForLevel(level)));

            dbContext.WordCards.Add(new WordCard
            {
                Id = Guid.NewGuid(),
                Text = text,
                Translation = string.IsNullOrWhiteSpace(translation) ? null : translation,
                Level = level,
                CreatedAtUtc = createdAt,
                LastReviewedAtUtc = lastReviewed,
                NextReviewAtUtc = nextReview.Date
            });

            result.ImportedCount++;
        }

        if (result.ImportedCount > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return result;
    }

    private static int ParseLevel(string? raw, int maxLevel)
    {
        if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var level))
        {
            return 1;
        }

        return Math.Clamp(level, 1, maxLevel);
    }

    private static DateTime ParseUtcOrFallback(string? raw, DateTime fallbackUtc)
    {
        if (DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var value))
        {
            return value;
        }

        return fallbackUtc;
    }

    private static DateTime? ParseNullableUtc(string? raw)
    {
        if (DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var value))
        {
            return value;
        }

        return null;
    }

    private int GetIntervalDaysForLevel(int level)
    {
        if (settings.LevelIntervalsDays.Count == 0)
        {
            return 1;
        }

        var index = Math.Clamp(level - 1, 0, settings.LevelIntervalsDays.Count - 1);
        return settings.LevelIntervalsDays[index];
    }

    private DateTime BuildNextReviewDateUtc(DateTime utcNow, int level)
    {
        var intervalDays = GetIntervalDaysForLevel(level);
        return utcNow.Date.AddDays(intervalDays);
    }
}
