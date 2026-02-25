using LeitnerPopUp.Domain;
using LeitnerPopUp.Domain.Entities;

namespace LeitnerPopUp.Application.Words
{
    public class SearchWordsUseCase
    {
        private readonly IWordRepository _repository;
        public SearchWordsUseCase(IWordRepository repository)
        {
            _repository = repository;
        }
        public async Task<List<Word>> ExecuteAsync(string searchTerm)
        {
            return await _repository.SearchAsync(searchTerm);
        }
    }
} 