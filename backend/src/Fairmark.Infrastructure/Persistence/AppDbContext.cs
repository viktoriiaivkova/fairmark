using Fairmark.Domain.Authentication;
using Fairmark.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Fairmark.Infrastructure.Persistence;

/// <summary>The EF Core session with the PostgreSQL database.</summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Case-insensitive text, used for emails. The migration enables this PostgreSQL extension.
        modelBuilder.HasPostgresExtension("citext");

        // Each entity is configured in its own IEntityTypeConfiguration<T> class in this project;
        // this line picks them all up, so OnModelCreating does not grow with every entity.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
