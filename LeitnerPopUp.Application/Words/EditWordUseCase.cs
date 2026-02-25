using LeitnerPopUp.Domain;
using LeitnerPopUp.Domain.Entities;

namespace LeitnerPopUp.Application.Words
{
    public class EditWordUseCase
    {
        private readonly IWordRepository _repository;
        public EditWordUseCase(IWordRepository repository)
        {
            _repository = repository;
        }
        public async Task ExecuteAsync(int id, string newText, string? newMeaning = null)
        {
            var word = await _repository.GetByIdAsync(id);
            if (word != null)
            {
                word.Text = newText;
                word.Meaning = newMeaning;
                await _repository.UpdateAsync(word);
            }
        }
    }
} 