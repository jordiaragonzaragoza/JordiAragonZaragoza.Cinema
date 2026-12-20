namespace JordiAragonZaragoza.Cinema.ServiceDefaults
{
    using System;
    using System.Collections.Generic;
    using OpenTelemetry.Context.Propagation;

    /// <summary>
    /// The OpenTelemetry counterpart of <see cref="IgnoreIncomingTraceContextPropagator"/>: it never extracts the trace
    /// context nor the baggage that a caller sends, and keeps injecting the own ones in the outgoing calls.
    /// <para>
    /// It is needed because the ASP.NET Core instrumentation of OpenTelemetry extracts the incoming context again with
    /// its own propagator: when the context that it extracts differs from the one of the span that ASP.NET Core
    /// created, it starts a sibling span with the caller's trace id, marks the framework span as not recorded, and
    /// exports the sibling. Ignoring the context only in ASP.NET Core is therefore not enough.
    /// </para>
    /// </summary>
    public sealed class IgnoreIncomingTextMapPropagator : TextMapPropagator
    {
        private readonly TextMapPropagator outgoing = new CompositeTextMapPropagator(
        [
            new TraceContextPropagator(),
            new BaggagePropagator(),
        ]);

        public override ISet<string>? Fields => this.outgoing.Fields;

        public override PropagationContext Extract<T>(
            PropagationContext context,
            T carrier,
            Func<T, string, IEnumerable<string>?> getter)
            => context;

        public override void Inject<T>(
            PropagationContext context,
            T carrier,
            Action<T, string, string> setter)
            => this.outgoing.Inject(context, carrier, setter);
    }
}
