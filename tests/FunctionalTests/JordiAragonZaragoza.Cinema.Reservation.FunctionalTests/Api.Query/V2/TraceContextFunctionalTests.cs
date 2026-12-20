namespace JordiAragonZaragoza.Cinema.Reservation.FunctionalTests.Api.Query.V2
{
    using System.Collections.Concurrent;
    using System.Diagnostics;
    using System.Net.Http;
    using System.Threading.Tasks;
    using AwesomeAssertions;
    using JordiAragonZaragoza.Cinema.Reservation.Api.Query;
    using JordiAragonZaragoza.Cinema.Reservation.Api.Query.Contracts.V2;
    using JordiAragonZaragoza.Cinema.Reservation.Api.Query.Contracts.V2.Showtime;
    using JordiAragonZaragoza.Cinema.Reservation.FunctionalTests.Api.Query.Common;
    using Xunit;
    using Xunit.Abstractions;

    using SeedValues = JordiAragonZaragoza.Cinema.Reservation.Worker.Seeder.SeedValues;

    public sealed class TraceContextFunctionalTests : BaseHttpRestfulApiFunctionalTests
    {
        private const string CallerTraceId = "0af7651916cd43dd8448eb211c80319c";

        public TraceContextFunctionalTests(
            FunctionalTestsFixture<Program> fixture,
            ITestOutputHelper outputHelper)
            : base(fixture, outputHelper)
        {
        }

        // A caller must not choose the trace of its request: the trace id goes into the metadata of the events.
        [Fact]
        public async Task Request_WithATraceparentHeader_ShouldStartItsOwnTrace()
        {
            var started = new ConcurrentBag<Activity>();
            using var listener = new ActivityListener
            {
                ShouldListenTo = source => source.Name == "Microsoft.AspNetCore",
                Sample = (ref ActivityCreationOptions<ActivityContext> options) => ActivitySamplingResult.AllData,
                ActivityStarted = activity => started.Add(activity),
            };
            ActivitySource.AddActivityListener(listener);

            var route = $"{Routes.ApiBase}{ShowtimeRoutes.GetShowtime}";
            var uri = EndpointRouteHelpers.BuildUriWithQueryParameters(
                route,
                ("showtimeId", SeedValues.ExampleShowtimeId.ToString()));

            using var request = new HttpRequestMessage(HttpMethod.Get, uri.PathAndQuery);
            request.Headers.Add("traceparent", $"00-{CallerTraceId}-b7ad6b7169203331-01");

            using var response = await this.Fixture.HttpClient.SendAsync(request);

            started.Should().NotBeEmpty("the hosting must have started an activity for the request");
            started.Should().NotContain(
                activity => activity.TraceId.ToString() == CallerTraceId,
                "the trace id sent by the caller must not be adopted");
        }
    }
}
