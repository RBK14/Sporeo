# Sporeo - engineering thesis project
# Copyright (c) 2026 Maciej Rybka
# SPDX-License-Identifier: MIT

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Sporeo.slnx Directory.Packages.props Directory.Build.props ./
COPY .editorconfig ./
COPY src/BuildingBlocks ./src/BuildingBlocks
COPY src/Modules/Identity ./src/Modules/Identity
COPY src/Platform/Sporeo.ServiceDefaults ./src/Platform/Sporeo.ServiceDefaults

RUN dotnet restore src/Modules/Identity/Sporeo.Identity.Migrator/Sporeo.Identity.Migrator.csproj
RUN dotnet publish src/Modules/Identity/Sporeo.Identity.Migrator/Sporeo.Identity.Migrator.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Sporeo.Identity.Migrator.dll"]
