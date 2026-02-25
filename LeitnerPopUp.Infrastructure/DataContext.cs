using LeitnerPopUp.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LeitnerPopUp.Infrastructure
{
    public class DataContext : DbContext
    {
        public DbSet<Word> Words { get; set; }

        public DataContext(DbContextOptions<DataContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            // Fluent API config if needed
        }
    }
} 