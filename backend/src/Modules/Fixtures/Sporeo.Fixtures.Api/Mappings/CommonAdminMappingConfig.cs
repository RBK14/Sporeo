// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Mapster;
using Sporeo.Fixtures.Application.Common.ExternalProviders;
using Sporeo.Fixtures.Application.Common.ReadModels;
using Sporeo.Fixtures.Contracts.Common;

namespace Sporeo.Fixtures.Api.Mappings;

internal sealed class CommonAdminMappingConfig : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<ExternalProviderReadModel, ExternalProviderResponse>()
            .MapToConstructor(true);

        config.NewConfig<AuditInfoReadModel, AuditInfoResponse>()
            .MapToConstructor(true);

        config.NewConfig<ExternalProviderDefinition, ExternalProviderInfoResponse>()
            .MapWith(src => new ExternalProviderInfoResponse(src.Key.Value, src.DisplayName));
    }
}
