using LeitnerPopUp.Domain;

namespace LeitnerPopUp.Application.Words
{
    public class MarkWordAsReviewedUseCase
    {
        private readonly IWordRepository _repository;
        public MarkWordAsReviewedUseCase(IWordRepository repository)
        {
            _repository = repository;
        }
        public async Task ExecuteAsync(int id, bool isKnown)
        {
            await _repository.MarkAsReviewedAsync(id, isKnown);
        }
    }
} 