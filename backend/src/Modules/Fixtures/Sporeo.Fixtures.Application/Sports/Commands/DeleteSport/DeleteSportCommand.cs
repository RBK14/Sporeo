using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;

namespace Sporeo.Fixtures.Application.Sports.Commands.DeleteSport;

/// <summary>
/// Soft-deletes the sport together with its leagues, seasons and fixtures.
/// Idempotent: deleting an already deleted sport succeeds without further changes.
/// </summary>
/// <param name="SportId">The identifier of the sport to delete.</param>
public sealed record DeleteSportCommand(SportId SportId) : ICommand;
