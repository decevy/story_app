using System.Text.Json;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace StoryApp.Modules.Stories.Infrastructure;

/// <summary>
/// Stores an enum as the snake_case text of its name (<c>WriterKind.Ai</c> as <c>ai</c>), the same text
/// <see cref="JsonNamingPolicy.SnakeCaseLower"/> gives in JSON. A name that is stored must therefore never be renamed.
/// </summary>
internal sealed class SnakeCaseEnumConverter<TEnum>() : ValueConverter<TEnum, string>(
    value => Names[value],
    name => Values[name])
    where TEnum : struct, Enum
{
    private static readonly Dictionary<TEnum, string> Names = Enum.GetValues<TEnum>()
        .ToDictionary(value => value, value => JsonNamingPolicy.SnakeCaseLower.ConvertName(value.ToString()));

    private static readonly Dictionary<string, TEnum> Values = Names.ToDictionary(pair => pair.Value, pair => pair.Key);
}
