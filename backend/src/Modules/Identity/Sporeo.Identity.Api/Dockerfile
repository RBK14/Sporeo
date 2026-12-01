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

RUN dotnet restore src/Modules/Identity/Sporeo.Identity.Api/Sporeo.Identity.Api.csproj
RUN dotnet publish src/Modules/Identity/Sporeo.Identity.Api/Sporeo.Identity.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Sporeo.Identity.Api.dll"]
