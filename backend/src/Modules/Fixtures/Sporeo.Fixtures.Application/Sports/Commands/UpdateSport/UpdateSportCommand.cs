using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;

namespace Sporeo.Fixtures.Application.Sports.Commands.UpdateSport;

/// <summary>
/// Corrects the display name of a sport.
/// Runs in an explicit transaction because the sport is locked against concurrent deletion and catalog updates.
/// Idempotent: repeating the request with the same name leaves the sport unchanged.
/// </summary>
/// <param name="SportId">The identifier of the sport to update.</param>
/// <param name="Sport">The manually entered sport data.</param>
public sealed record UpdateSportCommand(SportId SportId, UpdateSportDto Sport) : ICommand, ITransactionalCommand;
