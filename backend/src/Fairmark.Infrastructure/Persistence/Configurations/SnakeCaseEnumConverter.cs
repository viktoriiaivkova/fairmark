using System.Text.Json;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Fairmark.Infrastructure.Persistence.Configurations;

/// <summary>
/// Stores an enum as snake_case text (ADR-002, section 3), for example <c>TeamLead</c> as <c>team_lead</c>.
/// </summary>
public sealed class SnakeCaseEnumConverter<TEnum>() : ValueConverter<TEnum, string>(
    value => ToText(value),
    text => FromText(text))
    where TEnum : struct, Enum
{
    private static string ToText(TEnum value) =>
        JsonNamingPolicy.SnakeCaseLower.ConvertName(value.ToString());

    private static TEnum FromText(string text) =>
        Enum.Parse<TEnum>(text.Replace("_", string.Empty), ignoreCase: true);
}
