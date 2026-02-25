using LeitnerPopUp.Domain;
using LeitnerPopUp.Domain.Entities;

namespace LeitnerPopUp.Application.Words
{
    public class GetRandomWordForPopupUseCase
    {
        private readonly IWordRepository _repository;
        public GetRandomWordForPopupUseCase(IWordRepository repository)
        {
            _repository = repository;
        }
        public async Task<Word?> ExecuteAsync()
        {
            return await _repository.GetRandomForPopupAsync();
        }
    }
} 