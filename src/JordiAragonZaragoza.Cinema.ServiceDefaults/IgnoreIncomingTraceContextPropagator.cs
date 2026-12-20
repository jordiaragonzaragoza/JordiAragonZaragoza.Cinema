namespace JordiAragonZaragoza.Cinema.ServiceDefaults
{
    using System.Collections.Generic;
    using System.Diagnostics;

    /// <summary>
    /// Never adopts the trace context nor the baggage that a caller sends (traceparent, tracestate, baggage), and
    /// keeps propagating the own one to the outgoing calls.
    /// <para>
    /// ASP.NET Core makes the span of a request a child of the trace that the caller declares. The trace id ends up in
    /// the metadata of the events and the workers restore it, so a caller could choose the trace of the whole chain,
    /// attach its spans to the trace of someone else, force the sampling decision (flag 01) or hide itself from the
    /// traces (flag 00). Every request starts its own trace instead.
    /// </para>
    /// </summary>
    public sealed class IgnoreIncomingTraceContextPropagator : DistributedContextPropagator
    {
        private readonly DistributedContextPropagator outgoing = CreateDefaultPropagator();

        public override IReadOnlyCollection<string> Fields => this.outgoing.Fields;

        public override void Inject(Activity? activity, object? carrier, PropagatorSetterCallback? setter)
            => this.outgoing.Inject(activity, carrier, setter);

        public override void ExtractTraceIdAndState(
            object? carrier,
            PropagatorGetterCallback? getter,
            out string? traceId,
            out string? traceState)
        {
            traceId = null;
            traceState = null;
        }

        public override IEnumerable<KeyValuePair<string, string?>>? ExtractBaggage(
            object? carrier,
            PropagatorGetterCallback? getter)
            => null;
    }
}
