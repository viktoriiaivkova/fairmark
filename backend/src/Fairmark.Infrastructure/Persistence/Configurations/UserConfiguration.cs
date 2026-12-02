using Fairmark.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Fairmark.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="User"/> to the <c>users</c> table (Data Model page).</summary>
public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public const string EmailIndexName = "ix_users_email";

    public void Configure(EntityTypeBuilder<User> builder)
    {
        // The application generates the id, not the database.
        builder.Property(user => user.Id).ValueGeneratedNever();

        builder.Property(user => user.FirstName).HasMaxLength(User.NameMaxLength);
        builder.Property(user => user.LastName).HasMaxLength(User.NameMaxLength);

        // citext = case-insensitive text: the unique index treats A@x.com and a@x.com as the same email.
        builder.Property(user => user.Email).HasColumnType("citext");
        builder.HasIndex(user => user.Email).IsUnique().HasDatabaseName(EmailIndexName);

        builder.Property(user => user.SystemRole).HasConversion(new SnakeCaseEnumConverter<SystemRole>());
        builder.Property(user => user.Status).HasConversion(new SnakeCaseEnumConverter<UserStatus>());
    }
}
