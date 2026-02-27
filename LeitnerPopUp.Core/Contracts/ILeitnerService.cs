using LeitnerPopUp.Core.Entities;
using LeitnerPopUp.Core.Models;

namespace LeitnerPopUp.Core.Contracts;

public interface ILeitnerService
{
    Task<WordCard> AddWordAsync(string text, string? translation, DateTime utcNow, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WordCard>> GetDueWordsAsync(DateTime utcNow, int maxCount, CancellationToken cancellationToken = default);

    Task ReviewWordAsync(Guid cardId, bool remembered, DateTime utcNow, CancellationToken cancellationToken = default);

    Task<int> GetTotalWordsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WordCard>> GetDueTodayWordsAsync(DateTime utcNow, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LeitnerLevelGroup>> GetLevelGroupsAsync(DateTime utcNow, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WordCard>> GetWordsByLevelAsync(int level, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WordCard>> GetAllWordsAsync(CancellationToken cancellationToken = default);

    Task DeleteWordAsync(Guid cardId, CancellationToken cancellationToken = default);

    Task<string> ExportWordsToCsvAsync(CancellationToken cancellationToken = default);

    Task<ImportWordsResult> ImportWordsFromCsvAsync(string csvContent, DateTime utcNow, CancellationToken cancellationToken = default);
}
