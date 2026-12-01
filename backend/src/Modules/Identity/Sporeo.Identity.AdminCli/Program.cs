// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Identity.AdminCli;

// The arguments of the command stay away from the configuration of the host.
var cli = AdminCliParser.Parse(args);
if (cli.Command is null)
{
    await Console.Error.WriteLineAsync(cli.Error);
    await Console.Error.WriteLineAsync(AdminCliParser.Usage);
    return AdminCliRunner.Failure;
}

var builder = Host.CreateApplicationBuilder(cli.HostArgs);

builder.AddServiceDefaults();

builder.Services.AddAdminCli(builder.Configuration, builder.Environment);

// Disposed on return, which flushes the loggers, so the audit entry is written before the process exits.
using var host = builder.Build();

return await AdminCliRunner.RunAsync(host.Services, cli.Command, Console.Out);

// Declared, so the ASP.NET Core source generator does not make it public: tests that reference this project next to
// the API would then see two public Program classes.
internal partial class Program;
