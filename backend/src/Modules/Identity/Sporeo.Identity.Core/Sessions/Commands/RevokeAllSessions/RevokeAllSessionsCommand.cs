using Sporeo.BuildingBlocks.Application.Abstractions.Execution;

namespace Sporeo.Identity.Core.Sessions.Commands.RevokeAllSessions;

/// <summary>
/// Command that signs an account out of every device.
/// </summary>
/// <param name="UserId">The account whose sessions end.</param>
public sealed record RevokeAllSessionsCommand(Guid UserId) : ICommand;
