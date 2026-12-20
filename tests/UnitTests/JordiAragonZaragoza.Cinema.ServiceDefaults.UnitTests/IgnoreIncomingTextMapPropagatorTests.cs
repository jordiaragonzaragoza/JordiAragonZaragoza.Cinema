namespace JordiAragonZaragoza.Cinema.ServiceDefaults.UnitTests
{
    using System.Collections.Generic;
    using System.Diagnostics;
    using AwesomeAssertions;
    using OpenTelemetry;
    using OpenTelemetry.Context.Propagation;
    using Xunit;

    public sealed class IgnoreIncomingTextMapPropagatorTests
    {
        [Fact]
        public void Extract_ShouldReturnTheContextUntouched()
        {
            var headers = new Dictionary<string, string>
            {
                ["traceparent"] = "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01",
                ["baggage"] = "key=value",
            };
            var sut = new IgnoreIncomingTextMapPropagator();

            var result = sut.Extract(default, headers, GetHeader);

            result.ActivityContext.Should().Be(default(ActivityContext));
            result.Baggage.Should().Be(default(Baggage));
        }

        [Fact]
        public void Inject_ShouldKeepPropagatingTheOwnTraceToOutgoingCalls()
        {
            using var source = new ActivitySource("text-map-propagator-tests");
            using var listener = new ActivityListener
            {
                ShouldListenTo = candidate => candidate.Name == "text-map-propagator-tests",
                Sample = (ref ActivityCreationOptions<ActivityContext> options) => ActivitySamplingResult.AllData,
            };
            ActivitySource.AddActivityListener(listener);

            using var activity = source.StartActivity("operation");
            var carrier = new Dictionary<string, string>();
            var sut = new IgnoreIncomingTextMapPropagator();

            sut.Inject(new PropagationContext(activity!.Context, default), carrier, SetHeader);

            carrier.Should().ContainKey("traceparent");
        }

        private static IEnumerable<string>? GetHeader(Dictionary<string, string> carrier, string name)
            => carrier.TryGetValue(name, out var value) ? [value] : null;

        private static void SetHeader(Dictionary<string, string> carrier, string name, string value)
            => carrier[name] = value;
    }
}
