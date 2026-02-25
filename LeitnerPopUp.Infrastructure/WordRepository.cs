using LeitnerPopUp.Domain;
using LeitnerPopUp.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LeitnerPopUp.Infrastructure
{
    public class WordRepository : IWordRepository
    {
        private readonly DataContext _context;
        public WordRepository(DataContext context)
        {
            _context = context;
        }

        public async Task AddAsync(Word word)
        {
            _context.Words.Add(word);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Word word)
        {
            _context.Words.Update(word);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var word = await _context.Words.FindAsync(id);
            if (word != null)
            {
                _context.Words.Remove(word);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<Word?> GetByIdAsync(int id)
        {
            return await _context.Words.FindAsync(id);
        }

        public async Task<List<Word>> SearchAsync(string searchTerm)
        {
            return await _context.Words
                .Where(w => w.Text.Contains(searchTerm) || (w.Meaning != null && w.Meaning.Contains(searchTerm)))
                .ToListAsync();
        }

        public async Task<List<Word>> GetAllAsync()
        {
            return await _context.Words.ToListAsync();
        }

        public async Task<Word?> GetRandomForPopupAsync()
        {
            // انتخاب یک کلمه که مدت زیادی مرور نشده
            var now = DateTime.UtcNow;
            return await _context.Words
                .OrderBy(w => w.LastReviewedAt ?? DateTime.MinValue)
                .FirstOrDefaultAsync();
        }

        public async Task MarkAsReviewedAsync(int id, bool isKnown)
        {
            var word = await _context.Words.FindAsync(id);
            if (word != null)
            {
                word.LastReviewedAt = DateTime.UtcNow;
                word.IsKnown = isKnown;
                if (isKnown)
                    word.Box++;
                else
                    word.Box = 1;
                await _context.SaveChangesAsync();
            }
        }
    }
} 