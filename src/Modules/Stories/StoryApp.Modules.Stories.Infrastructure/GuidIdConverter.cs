using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace StoryApp.Modules.Stories.Infrastructure;

/// <summary>
/// Stores an id as the <see cref="Guid"/> inside it (a <c>uuid</c> column), and reads it back through the id's own
/// <c>From</c>, so a stored id passes the same validation as a new one.
/// </summary>
internal sealed class GuidIdConverter<TId>() : ValueConverter<TId, Guid>(
    id => id.Value,
    value => FromGuid(value))
    where TId : IVogen<TId, Guid>
{
    // A converter is an expression tree, which cannot call a static interface member such as TId.From directly.
    private static TId FromGuid(Guid value) => TId.From(value);
}
