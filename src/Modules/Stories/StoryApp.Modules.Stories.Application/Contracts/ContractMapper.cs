using Riok.Mapperly.Abstractions;

namespace StoryApp.Modules.Stories.Application.Contracts;

/// <summary>
/// Maps the domain's types to the contracts other modules see (PublicApi, IntegrationEvents), and back. Enums map by
/// name, so a value one side lacks fails the build.
/// </summary>
[Mapper(EnumMappingStrategy = EnumMappingStrategy.ByName)]
internal static partial class ContractMapper
{
    public static partial PublicApi.Seam ToPublic(Domain.Seam seam);

    public static partial Domain.Seam ToDomain(PublicApi.Seam seam);

    public static partial IntegrationEvents.WriterKind ToEvent(Domain.WriterKind kind);
}
