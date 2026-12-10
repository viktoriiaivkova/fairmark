using Fairmark.Domain.Authentication;
using Fairmark.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Fairmark.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="RefreshToken"/> to the <c>refresh_tokens</c> table (Data Model page).</summary>
public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.Property(token => token.Id).ValueGeneratedNever();

        // The token has no navigation property to User: only the foreign key.
        builder.HasOne<User>().WithMany().HasForeignKey(token => token.UserId);

        // Every refresh looks a token up by its hash.
        builder.HasIndex(token => token.TokenHash).IsUnique();

        // Logging out ends all tokens of one session (FM-29).
        builder.HasIndex(token => token.SessionId);
    }
}
