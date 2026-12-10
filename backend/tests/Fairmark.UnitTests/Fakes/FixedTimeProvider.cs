namespace Fairmark.UnitTests.Fakes;

/// <summary>A clock that shows <see cref="UtcNow"/>; a test can move it forward.</summary>
public sealed class FixedTimeProvider : TimeProvider
{
    public static readonly DateTimeOffset Now = new(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);

    public DateTimeOffset UtcNow { get; set; } = Now;

    public override DateTimeOffset GetUtcNow() => UtcNow;
}
