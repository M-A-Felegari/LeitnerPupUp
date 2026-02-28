using LeitnerPopUp.Core.Configuration;
using LeitnerPopUp.Core.Contracts;
using LeitnerPopUp.Core.Data;
using LeitnerPopUp.Core.Entities;
using LeitnerPopUp.Core.Models;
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
            NextReviewAtUtc = utcNow
        };

        dbContext.WordCards.Add(card);
        await dbContext.SaveChangesAsync(cancellationToken);
        return card;
    }

    public async Task<IReadOnlyList<WordCard>> GetDueWordsAsync(DateTime utcNow, int maxCount, CancellationToken cancellationToken = default)
    {
        var safeCount = maxCount <= 0 ? settings.DueBatchSize : maxCount;

        return await dbContext.WordCards
            .AsNoTracking()
            .Where(x => x.NextReviewAtUtc <= utcNow)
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
        var days = settings.LevelIntervalsDays[card.Level - 1];
        card.NextReviewAtUtc = utcNow.AddDays(days);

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
}
