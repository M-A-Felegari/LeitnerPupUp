using LeitnerPopUp.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace LeitnerPopUp.Core.Data;

public sealed class LeitnerDbContext(DbContextOptions<LeitnerDbContext> options) : DbContext(options)
{
    public DbSet<WordCard> WordCards => Set<WordCard>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        var card = modelBuilder.Entity<WordCard>();
        card.HasKey(x => x.Id);
        card.Property(x => x.Text).IsRequired().HasMaxLength(200);
        card.Property(x => x.Translation).HasMaxLength(400);
        card.Property(x => x.Level).IsRequired();
        card.Property(x => x.CreatedAtUtc).IsRequired();
        card.Property(x => x.NextReviewAtUtc).IsRequired();

        card.HasIndex(x => x.NextReviewAtUtc);
        card.HasIndex(x => x.Text);
    }
}
