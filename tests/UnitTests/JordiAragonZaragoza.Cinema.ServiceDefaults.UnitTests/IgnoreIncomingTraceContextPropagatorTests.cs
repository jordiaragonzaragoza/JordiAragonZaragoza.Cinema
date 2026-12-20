namespace JordiAragonZaragoza.Cinema.ServiceDefaults.UnitTests
{
    using System.Collections.Generic;
    using System.Diagnostics;
    using AwesomeAssertions;
    using Xunit;

    public sealed class IgnoreIncomingTraceContextPropagatorTests
    {
        private const string IncomingTraceParent = "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01";

        [Fact]
        public void ExtractTraceIdAndState_ShouldIgnoreWhatTheCallerSends()
        {
            var headers = new Dictionary<string, string>
            {
                ["traceparent"] = IncomingTraceParent,
                ["tracestate"] = "vendor=value",
            };
            var sut = new IgnoreIncomingTraceContextPropagator();

            sut.ExtractTraceIdAndState(headers, GetHeader, out var traceId, out var traceState);

            traceId.Should().BeNull();
            traceState.Should().BeNull();
        }

        [Fact]
        public void ExtractBaggage_ShouldIgnoreWhatTheCallerSends()
        {
            var headers = new Dictionary<string, string> { ["baggage"] = "key=value" };
            var sut = new IgnoreIncomingTraceContextPropagator();

            sut.ExtractBaggage(headers, GetHeader).Should().BeNull();
        }

        [Fact]
        public void Inject_ShouldKeepPropagatingTheOwnTraceToOutgoingCalls()
        {
            using var source = new ActivitySource("propagator-tests");
            using var listener = new ActivityListener
            {
                ShouldListenTo = candidate => candidate.Name == "propagator-tests",
                Sample = (ref ActivityCreationOptions<ActivityContext> options) => ActivitySamplingResult.AllData,
            };
            ActivitySource.AddActivityListener(listener);

            using var activity = source.StartActivity("operation");
            var carrier = new Dictionary<string, string>();
            var sut = new IgnoreIncomingTraceContextPropagator();

            sut.Inject(activity, carrier, SetHeader);

            carrier.Should().ContainKey("traceparent");
        }

        private static void GetHeader(object? carrier, string fieldName, out string? fieldValue, out IEnumerable<string>? fieldValues)
        {
            var headers = (Dictionary<string, string>)carrier!;
            fieldValue = headers.TryGetValue(fieldName, out var value) ? value : null;
            fieldValues = null;
        }

        private static void SetHeader(object? carrier, string fieldName, string fieldValue)
        {
            ((Dictionary<string, string>)carrier!)[fieldName] = fieldValue;
        }
    }
}
