// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

var builder = DistributedApplication.CreateBuilder(args);

// The topology is shared with Sporeo.E2E.AppHost (see SporeoTopology.cs). Locally the data outlives a restart, and
// the web app is the Vite dev server of web-admin.
builder.AddSporeo(new SporeoTopologyOptions(PersistData: true, WebOrigin: "http://localhost:5173"));

builder.Build().Run();
