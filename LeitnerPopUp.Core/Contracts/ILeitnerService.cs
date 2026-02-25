using LeitnerPopUp.Core.Entities;

namespace LeitnerPopUp.Core.Contracts;

public interface ILeitnerService
{
    Task<WordCard> AddWordAsync(string text, string? translation, DateTime utcNow, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WordCard>> GetDueWordsAsync(DateTime utcNow, int maxCount, CancellationToken cancellationToken = default);

    Task ReviewWordAsync(Guid cardId, bool remembered, DateTime utcNow, CancellationToken cancellationToken = default);

    Task<int> GetTotalWordsAsync(CancellationToken cancellationToken = default);
}
