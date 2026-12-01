// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Identity.AdminCli;

/// <summary>
/// The outcome of <see cref="AdminCliParser.Parse"/>.
/// </summary>
/// <param name="Command">The command to run, or <see langword="null"/> when the arguments are invalid.</param>
/// <param name="Error">Why the arguments are invalid, or <see langword="null"/> when they are not.</param>
/// <param name="HostArgs">
/// The arguments left for the host builder, without those of the CLI, such as <c>--environment Production</c>.
/// </param>
public sealed record AdminCliParseResult(AdminCliCommand? Command, string? Error, string[] HostArgs);

/// <summary>
/// Reads the administrator CLI command from the arguments of the process. Exactly one command is required.
/// </summary>
/// <remarks>
/// The arguments of the CLI are taken out before the host is built: the command-line configuration provider would
/// otherwise read <c>--create-admin admin@sporeo.app</c> as a configuration key with a value.
/// </remarks>
public static class AdminCliParser
{
    /// <summary>
    /// The display name of an account created without <c>--display-name</c>, the same as the development seed.
    /// </summary>
    public const string DefaultDisplayName = "Administrator";

    /// <summary>
    /// How to run the commands, printed with every argument error.
    /// </summary>
    public const string Usage =
        """
        Usage:
          --create-admin <email> [--display-name <name>]   create an administrator account and e-mail it the link that sets its password
          --grant-admin <email>                            grant the Admin role to an existing account
          --revoke-admin <email>                           revoke the Admin role and end all sessions of the account
        """;

    private const string DisplayNameOption = "--display-name";

    private static readonly Dictionary<string, AdminCliCommandKind> CommandOptions = new(StringComparer.Ordinal)
    {
        ["--create-admin"] = AdminCliCommandKind.CreateAdmin,
        ["--grant-admin"] = AdminCliCommandKind.GrantAdmin,
        ["--revoke-admin"] = AdminCliCommandKind.RevokeAdmin
    };

    /// <summary>
    /// Parses the arguments of the process.
    /// </summary>
    /// <param name="args">The arguments of the process.</param>
    /// <returns>The command, or the reason the arguments are invalid.</returns>
    public static AdminCliParseResult Parse(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        var hostArgs = new List<string>();
        var commands = new List<(AdminCliCommandKind Kind, string Email)>();
        string? displayName = null;

        for (var index = 0; index < args.Length; index++)
        {
            var arg = args[index];

            if (CommandOptions.TryGetValue(arg, out var kind))
            {
                if (!TryReadValue(args, ref index, out var email))
                {
                    return Invalid($"{arg} needs the e-mail address of the account.");
                }

                commands.Add((kind, email));
            }
            else if (arg == DisplayNameOption)
            {
                if (displayName is not null)
                {
                    return Invalid($"{DisplayNameOption} is given more than once.");
                }

                if (!TryReadValue(args, ref index, out displayName))
                {
                    return Invalid($"{DisplayNameOption} needs a value.");
                }
            }
            else
            {
                hostArgs.Add(arg);
            }
        }

        if (commands.Count == 0)
        {
            return displayName is null
                ? Invalid("Give a command.")
                : Invalid($"{DisplayNameOption} goes only with --create-admin.");
        }

        if (commands.Count > 1)
        {
            return Invalid("Run one command at a time.");
        }

        var (commandKind, commandEmail) = commands[0];
        if (displayName is not null && commandKind != AdminCliCommandKind.CreateAdmin)
        {
            return Invalid($"{DisplayNameOption} goes only with --create-admin.");
        }

        var command = new AdminCliCommand(
            commandKind,
            commandEmail,
            commandKind == AdminCliCommandKind.CreateAdmin ? displayName ?? DefaultDisplayName : null);

        return new AdminCliParseResult(command, null, hostArgs.ToArray());
    }

    // The value is the next argument; another option there means the value is missing.
    private static bool TryReadValue(string[] args, ref int index, out string value)
    {
        if (index + 1 >= args.Length || args[index + 1].StartsWith("--", StringComparison.Ordinal))
        {
            value = string.Empty;
            return false;
        }

        index++;
        value = args[index];
        return true;
    }

    private static AdminCliParseResult Invalid(string error) => new(null, error, []);
}
