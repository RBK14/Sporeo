// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Diagnostics;

namespace Sporeo.Gateway.Observability;

/// <summary>
/// Starts every trace in the gateway: the trace context and the baggage a client sends (<c>traceparent</c>,
/// <c>tracestate</c>, <c>baggage</c>) are not read, so a client can neither choose the trace id, which is the
/// correlation id of its request, nor slip baggage into the services. The context of the gateway is still injected
/// into the requests it forwards, so each service continues its trace.
/// </summary>
/// <remarks>
/// ASP.NET Core reads the incoming context with the propagator of the service provider, which this one replaces.
/// YARP injects the outgoing context with <see cref="DistributedContextPropagator.Current"/>, replacing the headers
/// the client sent.
/// </remarks>
internal sealed class UntrustedTraceContextPropagator(DistributedContextPropagator inner) : DistributedContextPropagator
{
    /// <inheritdoc />
    public override IReadOnlyCollection<string> Fields => inner.Fields;

    /// <inheritdoc />
    public override void Inject(Activity? activity, object? carrier, PropagatorSetterCallback? setter) =>
        inner.Inject(activity, carrier, setter);

    /// <inheritdoc />
    public override void ExtractTraceIdAndState(
        object? carrier,
        PropagatorGetterCallback? getter,
        out string? traceId,
        out string? traceState)
    {
        traceId = null;
        traceState = null;
    }

    /// <inheritdoc />
    public override IEnumerable<KeyValuePair<string, string?>>? ExtractBaggage(
        object? carrier,
        PropagatorGetterCallback? getter) => null;
}
