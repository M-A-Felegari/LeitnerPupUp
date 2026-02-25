using LeitnerPopUp.Domain.Entities;

namespace LeitnerPopUp.Domain
{
    public interface IWordRepository
    {
        Task AddAsync(Word word);
        Task UpdateAsync(Word word);
        Task DeleteAsync(int id);
        Task<Word?> GetByIdAsync(int id);
        Task<List<Word>> SearchAsync(string searchTerm);
        Task<List<Word>> GetAllAsync();
        Task<Word?> GetRandomForPopupAsync();
        Task MarkAsReviewedAsync(int id, bool isKnown);
    }
} 