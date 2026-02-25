using LeitnerPopUp.Domain;
using LeitnerPopUp.Domain.Entities;

namespace LeitnerPopUp.Application.Words
{
    public class GetAllWordsUseCase
    {
        private readonly IWordRepository _repository;
        public GetAllWordsUseCase(IWordRepository repository)
        {
            _repository = repository;
        }
        public async Task<List<Word>> ExecuteAsync()
        {
            return await _repository.GetAllAsync();
        }
    }
} 