using Sporeo.BuildingBlocks.Application.Abstractions.Execution;

namespace Sporeo.Fixtures.Application.Common.ExternalProviders.GetExternalProviders;

/// <summary>
/// Query that lists the supported external data providers, for provider filters and labels.
/// </summary>
public sealed record GetExternalProvidersQuery : IQuery<IReadOnlyList<ExternalProviderDefinition>>;
