namespace Fairmark.Domain.Users;

/// <summary>An account in Fairmark.</summary>
public sealed class User
{
    public const int NameMaxLength = 100;
    public const int EmailMaxLength = 254;

    // EF Core also uses this constructor to rebuild a user from a database row:
    // it matches the parameters to the properties by name.
    private User(
        Guid id,
        string firstName,
        string lastName,
        string email,
        string passwordHash,
        SystemRole systemRole,
        UserStatus status,
        DateTimeOffset createdAt)
    {
        Id = id;
        FirstName = firstName;
        LastName = lastName;
        Email = email;
        PasswordHash = passwordHash;
        SystemRole = systemRole;
        Status = status;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public string FirstName { get; private set; }

    public string LastName { get; private set; }

    /// <summary>Unique. The database compares emails case-insensitively.</summary>
    public string Email { get; private set; }

    /// <summary>The password itself is never stored (FM-26 AC-8).</summary>
    public string PasswordHash { get; private set; }

    public SystemRole SystemRole { get; private set; }

    public UserStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>
    /// Creates the account of a newly registered person. It is always an active student
    /// (BR-01, FM-26 AC-6): the caller cannot choose another role or status.
    /// </summary>
    public static User Register(
        string firstName, string lastName, string email, string passwordHash, DateTimeOffset createdAt) =>
        new(
            Guid.CreateVersion7(createdAt),
            firstName.Trim(),
            lastName.Trim(),
            email.Trim(),
            passwordHash,
            SystemRole.Student,
            UserStatus.Active,
            createdAt);

    /// <summary>Blocks the account: the user can no longer log in (BR-13, FM-27 AC-3).</summary>
    public void Block() => Status = UserStatus.Blocked;
}
