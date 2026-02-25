using LeitnerPopUp.Domain;
using LeitnerPopUp.Domain.Entities;

namespace LeitnerPopUp.Application.Words
{
    public class AddWordUseCase
    {
        private readonly IWordRepository _repository;
        public AddWordUseCase(IWordRepository repository)
        {
            _repository = repository;
        }
        public async Task ExecuteAsync(string text, string? meaning = null)
        {
            var word = new Word { Text = text, Meaning = meaning };
            await _repository.AddAsync(word);
        }
    }
} 