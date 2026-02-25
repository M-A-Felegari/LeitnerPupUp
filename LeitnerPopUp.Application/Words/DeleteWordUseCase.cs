using LeitnerPopUp.Domain;

namespace LeitnerPopUp.Application.Words
{
    public class DeleteWordUseCase
    {
        private readonly IWordRepository _repository;
        public DeleteWordUseCase(IWordRepository repository)
        {
            _repository = repository;
        }
        public async Task ExecuteAsync(int id)
        {
            await _repository.DeleteAsync(id);
        }
    }
} 