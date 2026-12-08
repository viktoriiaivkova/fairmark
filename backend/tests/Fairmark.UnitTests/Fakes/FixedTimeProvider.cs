namespace Fairmark.UnitTests.Fakes;

/// <summary>A clock that always shows <see cref="Now"/>.</summary>
public sealed class FixedTimeProvider : TimeProvider
{
    public static readonly DateTimeOffset Now = new(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => Now;
}
